using System;
using UnityEngine;
using UI=UnityEngine.UI;

namespace StarColor
{
    // Colour the final foreground vertices only. Image.color is also sampled
    // as the original colour by VoidHud. Never feed a dyed value back into it.
    internal sealed class PaletteIconRing : UI.BaseMeshEffect
    {
        protected override void OnEnable(){
            base.OnEnable();
            FlowRenderer.IconChanged+=Refresh;
        }
        protected override void OnDisable(){
            FlowRenderer.IconChanged-=Refresh;
            base.OnDisable();
        }
        void Refresh(){
            if(graphic)graphic.SetVerticesDirty();
        }
        public override void ModifyMesh(UI.VertexHelper vertices){
            if(!FlowRenderer.SkinHud || !IsActive())return;
            var tint=FlowRenderer.RingTint;
            UIVertex vertex=default;
            for(int i=0,n=vertices.currentVertCount;i<n;i++){
                vertices.PopulateUIVertex(ref vertex,i);
                tint.a=vertex.color.a;
                vertex.color=tint;
                vertices.SetUIVertex(vertex,i);
            }
        }
    }

    // SilkSpool adds and recycles direct children, including partial and
    // regenerating units. A replacement can leave the child count unchanged.
    internal sealed class PaletteSilkSlots : MonoBehaviour
    {
        bool changed=true;
        void OnEnable()=>changed=true;
        void OnTransformChildrenChanged()=>changed=true;

        internal void Refresh()
        {
            if(!changed)return;
            changed=false;
            var bar=transform;
            for(int i=0,n=bar.childCount;i<n;i++){
                var slot=bar.GetChild(i);
                if(slot.GetComponent<SilkChunk>())
                    FlowRenderer.Local(slot.GetComponent<MeshRenderer>(),FlowRenderer.NativeSpool);
            }
        }
    }

    public sealed partial class Plugin
    {
        HeroController paletteHero;
        Renderer paletteBody;
        Transform paletteRoot, paletteHealth;
        SilkSpool paletteSpool;
        PaletteSilkSlots paletteSlots;
        int paletteMasks=-1;

        void UpdateRenderers()
        {
            FlowRenderer.Tick();
            if(!FlowRenderer.OnSkin)return;
            var hero=HeroController.UnsafeInstance;
            if(hero && hero!=paletteHero){
                paletteHero=hero;
                paletteBody=hero.GetComponent<Renderer>();
                FlowRenderer.Local(paletteBody,FlowRenderer.Body);
                BindAttacks(hero);
            }
            if(!FlowRenderer.SkinHud)return;
            var cameras=GameCameras.SilentInstance;
            if(!cameras || !cameras.hudCanvasSlideOut)return;
            var root=cameras.hudCanvasSlideOut.transform;
            if(root!=paletteRoot){
                paletteRoot=root;
                paletteHealth=null;
                paletteSpool=null;
                paletteSlots=null;
                BindToolIcons(root.Find("Tool Icons"));
            }
            BindSilkSpool(cameras.silkSpool);
            if(!paletteHealth){
                paletteHealth=root.Find("Health");
                paletteMasks=-1;
            }
            // Health 2+ is cloned when the player gains masks. Visit only
            // those slots, leaving the low-health light and status icons alone.
            if(!paletteHealth || paletteHealth.childCount==paletteMasks)return;
            paletteMasks=paletteHealth.childCount;
            for(int i=0;i<paletteMasks;i++){
                var mask=paletteHealth.GetChild(i);
                if(!mask.name.StartsWith("Health ",StringComparison.Ordinal))continue;
                HealthPart(mask);
                HealthPart(mask.Find("Idle"));
                HealthPart(mask.Find("Idle Hive"));
                HealthPart(mask.Find("Idle Bound"));
                HealthPart(mask.Find("Fractured Mask"));
            }
        }
        static void HealthPart(Transform part)
        {
            if(part)FlowRenderer.Local(part.GetComponent<MeshRenderer>(),FlowRenderer.NativeHud);
        }
        static void BindToolIcons(Transform icons)
        {
            if(!icons)return;
            for(int i=0,n=icons.childCount;i<n;i++){
                var slot=icons.GetChild(i);
                if(!slot.GetComponent<ToolHudIcon>())continue;
                var icon=slot.Find("Parent/Tool Icon");
                if(icon)FlowRenderer.Local(icon.GetComponent<SpriteRenderer>(),FlowRenderer.ToolIcon);
                var ring=slot.Find("Parent/Canvas/Background Image/Radial Image");
                if(ring && ring.GetComponent<UI.Image>() && !ring.GetComponent<PaletteIconRing>())
                    ring.gameObject.AddComponent<PaletteIconRing>();
            }
        }
        void BindSilkSpool(SilkSpool spool)
        {
            if(!spool)return;
            if(spool!=paletteSpool || !paletteSlots){
                var view=spool.transform;
                if(!view.IsChildOf(paletteRoot))return;
                var bar=view.Find("Thread Spool/Parent");
                if(!bar)return;
                // Keep custom progress shaders, particles and
                // cutscene overlays on their original rendering paths.
                void Part(string path,int kind=FlowRenderer.NativeSpool){
                    var part=view.Find(path);
                    if(part)FlowRenderer.Local(part.GetComponent<MeshRenderer>(),kind);
                }
                // The parent draws the equipped crest frame. Only the child
                // and its burst are the silk reservoir, not silk status chunks.
                Part("Bind Orb",FlowRenderer.Badge);
                Part("Bind Orb/Orb",FlowRenderer.Orb);
                Part("Bind Orb/Burst Anim",FlowRenderer.Orb);
                Part("Spool Appear");
                const string row="Thread Spool/Parent/";
                Part(row+"Active/Cap L");
                Part(row+"Active/Cap R");
                Part(row+"Active/Cap R/Cap Extend");
                Part(row+"Active/Seg1 Parent/Seg1");
                Part(row+"Bind Notch");
                Part(row+"Extender Tool/Extender Sprite");
                Part(row+"Broken");
                Part(row+"Cursed");
                paletteSlots=bar.GetComponent<PaletteSilkSlots>();
                if(!paletteSlots)paletteSlots=bar.gameObject.AddComponent<PaletteSilkSlots>();
                paletteSpool=spool;
            }
            paletteSlots.Refresh();
        }
        void ReleaseRenderers(){
            FlowRenderer.Suspend();
            paletteRoot=paletteHealth=null;paletteHero=null;paletteBody=null;
            paletteSpool=null;paletteSlots=null;
        }
    }
}
