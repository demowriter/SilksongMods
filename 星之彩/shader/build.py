"""Build the embedded D3D11 sprite shader from local Windows render bindings."""
from hashlib import sha256
from pathlib import Path
import argparse
import os
import struct
import subprocess
import tempfile

import lz4.block
import UnityPy

HERE = Path(__file__).resolve().parent
LAYOUT = ["a83488b096acf7bbb7e17c53dffb3b465df1d9dcff071ef08ab19d8848e208cb", "f7962562a240a45dca1755362f80a006c9beaa38db6da830bfc95c6d9648bfae"]


def compile_stage(fxc, vertex, source):
    with tempfile.TemporaryDirectory() as folder:
        target = Path(folder) / "stage.bin"
        mode = ["/D", "VERTEX", "/T", "vs_4_0", "/E", "vsMain"] if vertex else [
            "/T", "ps_4_0", "/E", "psMain"]
        subprocess.run([fxc, "/nologo", "/O3", "/Qstrip_reflect", "/Qstrip_debug",
                        *mode, "/Fo", str(target), source], cwd=HERE, check=True)
        return target.read_bytes()


def program(tree, dxbc, name):
    # The two new stages share the native position/colour/UV streams, flash
    # constants, clocks, sprite flip, matrices and three texture slots. Retain
    # only the binding records and input layout. Remove all player GPU code.
    shader = tree["m_ParsedForm"]
    assert tree["platforms"] == [4] and tree["offsets"] == [[0]] and tree["stageCounts"] == [2]
    blob = lz4.block.decompress(bytes(tree["compressedBlob"]), uncompressed_size=tree["decompressedLengths"][0][0])

    def block(index):
        off, size, stream = struct.unpack_from("<III", blob, 4 + 12 * index)
        assert stream == 0 and off + size <= len(blob)
        return blob[off:off + size]

    sub, = shader["m_SubShaders"]
    render, = sub["m_Passes"]
    render["m_HasInstancingVariant"] = False
    entries = []
    for stage, key, code, gpu in zip(range(2), ("progVertex", "progFragment"), dxbc, (15, 17)):
        prog = render[key]
        groups = prog["m_PlayerSubPrograms"]
        params = prog["m_ParameterBlobIndices"]
        tier, = [i for i, values in enumerate(groups) if values]
        variants = groups[tier]
        base, = [v for v in variants if not v["m_KeywordIndices"]]
        index, = [i for i, v in enumerate(variants) if {
            shader["m_KeywordNames"][k] for k in v["m_KeywordIndices"]
        } == {"ENABLE_SPRITEFLASH", "TIME_OFFSET_WORLDPOS"}]
        layout = block(params[tier][index])
        assert sha256(layout).hexdigest() == LAYOUT[stage], "Review Windows sprite bindings for this player"
        header = block(base["m_BlobIndex"])
        assert base["m_GpuProgramType"] == gpu and header[70:74] == code[:4] == b"DXBC"
        assert struct.unpack_from("<I", code, 24)[0] == len(code)
        channels = header[32 + ((struct.unpack_from("<I", header, 28)[0] + 3) & ~3):]
        assert len(channels) == (32 if stage == 0 else 8)
        payload = header[32:70] + code
        binary = header[:28] + struct.pack("<I", len(payload)) + payload + bytes(-len(payload) % 4) + channels
        groups[tier] = [dict(base, m_BlobIndex=len(entries) + 1)]
        params[tier] = [len(entries)]
        entries.extend([layout, binary])

    pos = 4 + 12 * len(entries)
    table = struct.pack("<I", len(entries))
    for payload in entries:
        table += struct.pack("<III", pos, len(payload), 0)
        pos += len(payload)
    data = table + b"".join(entries)
    assert data.count(b"DXBC") == 2
    packed = lz4.block.compress(data, store_size=False)
    tree.update(compressedBlob=list(packed), compressedLengths=[[len(packed)]],
                decompressedLengths=[[len(data)]], m_Dependencies=[])
    shader.update(m_Name=name, m_FallbackName="", m_CustomEditorName="")
    for i, word in enumerate(struct.unpack("<4I", sha256(data).digest()[:16])):
        tree["m_AssetGUID"][f"data[{i}]"] = word
    return data


def build(game, fxc, key, source):
    path_id = f"assets/{key}.shader"
    name = f"StarColor/{source}"
    UnityPy.config.FALLBACK_UNITY_VERSION = "6000.0.61f1"
    path = game / "Hollow Knight Silksong_Data/StreamingAssets/aa/StandaloneWindows64/shaders_assets_all.bundle"
    env = UnityPy.load(str(path))
    for item in env.objects:
        if item.type.name == "Shader":
            tree = item.read_typetree()
            if tree["m_ParsedForm"]["m_Name"] == "Sprites/Shining":
                break
    else:
        raise ValueError("Missing Windows sprite layout")
    data = program(tree, [compile_stage(fxc, v, source + ".hlsl") for v in (True, False)], name)
    item.save_typetree(tree)
    asset = item.assets_file
    bundle, = (o for o in asset.objects.values() if o.type.name == "AssetBundle")
    meta = bundle.read_typetree()
    ref = dict(m_FileID=0, m_PathID=item.path_id)
    meta.update(m_Name=key, m_AssetBundleName=key, m_Dependencies=[],
                m_PreloadTable=[ref], m_Container=[(path_id, dict(preloadIndex=0, preloadSize=1, asset=ref))])
    bundle.save_typetree(meta)
    asset.objects = {o.path_id: o for o in (bundle, item)}
    asset.externals.clear()
    asset.mark_changed()
    env.file.files = {"CAB-" + sha256(data).hexdigest()[:32]: asset}
    result = env.file.save(packer="lz4")
    check = UnityPy.load(result)
    assert sorted(obj.type.name for obj in check.objects) == ["AssetBundle", "Shader"]
    assert check.container[path_id].read_typetree()["m_ParsedForm"]["m_Name"] == name
    assert all(int(a._m_target_platform) == 19 and not a.externals for a in check.assets)
    target = HERE.parent / f"assets/{key}.bundle"
    target.write_bytes(result)
    print("Built", target, len(result), "bytes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("game", type=Path)
    parser.add_argument("--fxc", type=Path)
    args = parser.parse_args()
    kit = Path(os.environ["ProgramFiles(x86)"]) / "Windows Kits/10/bin"
    for key, source in (("starcolor", "Flow"), ("astral", "Astral")):
        build(args.game, args.fxc or sorted(kit.glob("*/x64/fxc.exe"))[-1], key, source)
