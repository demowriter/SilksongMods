using System;
using System.Collections.Generic;
using System.Reflection;
using TeamCherry.Localization;
using UnityEngine;

namespace SilkHealthBars
{
    internal sealed class EnemyMonitor
    {
        static readonly FieldInfo InitialHp = typeof(HealthManager).GetField("initHp", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo Size = typeof(HealthManager).GetField("enemySize", BindingFlags.NonPublic | BindingFlags.Instance);

        internal abstract class Meter
        {
            internal Health Health;
            internal float Alpha, X, Y;
            internal abstract string Title(int index, LanguageCode code);
        }

        internal sealed class Enemy : Meter
        {
            readonly EnemyMonitor owner;
            readonly Action damage;
            readonly Renderer body;
            readonly Collider2D collider;
            readonly bool large;
            readonly string encounter;
            internal readonly int Id;
            internal readonly HealthManager Actor;
            internal int Seen;
            internal Tier Tier;
            int number = -1;
            LanguageCode language;
            string title;

            internal Enemy(EnemyMonitor owner, HealthManager actor, int id, double now, bool newArrival)
            {
                this.owner = owner;
                Actor = actor;
                Id = id;
                encounter = BossNames.Match(actor);
                body = actor.GetComponent<Renderer>();
                collider = actor.GetComponent<Collider2D>();
                if (!body && !collider) body = actor.GetComponentInChildren<Renderer>();
                large = Size?.GetValue(actor) is HealthManager.EnemySize s && s == HealthManager.EnemySize.Large;
                int max = actor.hp;
                if (actor.HasTakenDamage() && InitialHp?.GetValue(actor) is int initial && initial < 50000)
                    max = Math.Max(initial, max);
                Health = new Health(max);
                Health.Observe(actor.hp, now, ref owner.sequence, newArrival);
                damage = OnDamage;
                actor.TookDamage += damage;
            }

            void OnDamage()
            {
                if (Actor && Actor.hp > 0 && Actor.hp < Health.Current)
                    Health.Observe(Actor.hp, Time.unscaledTimeAsDouble * 1000, ref owner.sequence);
            }

            internal void Release()
            {
                if (Actor) Actor.TookDamage -= damage;
            }

            internal void Sample(double now)
            {
                Health.Observe(Actor.hp, now, ref owner.sequence);
                Tier = Health.Classify(Health.Max, encounter != null, large, Actor.EnemyType == HealthManager.EnemyTypes.Armoured);
            }

            internal override string Title(int index, LanguageCode code)
            {
                if (number != index || language != code || title == null)
                {
                    number = index;
                    language = code;
                    title = BossNames.DisplayName(Actor, encounter, code);
                    if (index > 0) title += "  #" + index.ToString("00");
                }
                return title;
            }

            internal bool Project(Camera camera, Rect area, float scale)
            {
                Vector3 anchor = Actor.transform.position;
                if (body && body.enabled || collider && collider.enabled)
                {
                    var bounds = body && body.enabled ? body.bounds : collider.bounds;
                    anchor.x = bounds.center.x;
                    anchor.y = bounds.max.y + .32f;
                }
                else anchor.y += 1.15f;
                Vector3 p = camera.WorldToScreenPoint(anchor);
                X = (p.x - area.xMin) / scale;
                Y = (area.yMax - p.y) / scale;
                return p.z > 0 && p.x >= area.xMin && p.x <= area.xMax &&
                       p.y >= area.yMin && p.y <= area.yMax + area.height * .06f;
            }
        }

        readonly Dictionary<int, Enemy> byId = new(32);
        readonly List<Enemy> ordered = new(32);
        internal readonly List<Meter> Bosses = new(4);
        internal readonly List<Enemy> Elites = new(8), Normal = new(16);
        internal int Focus { get; private set; }
        int frame;
        long sequence;
        bool started;

        internal void Clear()
        {
            foreach (var enemy in ordered) enemy.Release();
            ordered.Clear();
            byId.Clear();
            ResetFrame();
            started = false;
        }

        void ResetFrame()
        {
            Bosses.Clear();
            Elites.Clear();
            Normal.Clear();
            Focus = 0;
        }

        void Inspect(HealthManager actor, double now)
        {
            if (!actor || !actor.isActiveAndEnabled ||
                !Health.Trackable(actor.hp, actor.isDead, actor.SendDamageTo || actor.IsPartOfSendToTarget)) return;
            int id = actor.GetInstanceID();
            if (!byId.TryGetValue(id, out Enemy enemy) || !ReferenceEquals(enemy.Actor, actor))
            {
                if (enemy != null) { enemy.Release(); ordered.Remove(enemy); }
                enemy = new Enemy(this, actor, id, now, started);
                byId[id] = enemy;
                ordered.Add(enemy);
            }
            enemy.Seen = frame;
            enemy.Sample(now);
        }

        internal void Include(Meter boss)
        {
            if (Bosses.Count != 0 && boss.Health.LastHit > Bosses[Focus].Health.LastHit) Focus = Bosses.Count;
            Bosses.Add(boss);
        }

        internal void Update(Camera camera, Rect viewport, float scale, Options options, double now)
        {
            ResetFrame();
            frame++;
            // The current game returns its existing List. Do not box its enumerator on every frame.
            var active = HealthManager.EnumerateActiveEnemies();
            if (active is IList<HealthManager> list)
            {
                for (int i = 0; i < list.Count; i++) Inspect(list[i], now);
            }
            else if (active != null) foreach (var actor in active) Inspect(actor, now);
            started = true;
            // Keep spawn order even if the active list reorders actors during a fight.
            for (int i = ordered.Count - 1; i >= 0; --i)
            {
                Enemy enemy = ordered[i];
                if (enemy.Seen == frame) continue;
                enemy.Release();
                byId.Remove(enemy.Id);
                ordered.RemoveAt(i);
            }
            foreach (var enemy in ordered)
            {
                enemy.Alpha = enemy.Health.Opacity(options.Display(enemy.Tier), options.Duration(enemy.Tier), now);
                if (enemy.Alpha <= 0 || !enemy.Project(camera, viewport, scale)) continue;
                switch (enemy.Tier)
                {
                    case Tier.Boss: Include(enemy); break;
                    case Tier.Elite: Elites.Add(enemy); break;
                    default: Normal.Add(enemy); break;
                }
            }
        }
    }
}
