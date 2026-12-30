using UnityEngine;
using GlobalEnums;

namespace StarColor
{
    // Local queries only. Keep combat separate from the dressing-room animation and
    // never drive enemy HP on a network client. Shared boss hurtboxes count once.
    internal sealed class AstralFamiliar
    {
        // One local player. Keep only timing and the held edge across visual resets and re-equips.
        static readonly FamiliarFlight.JudgementClock liveClock=new FamiliarFlight.JudgementClock();
        internal readonly FamiliarFlight Flight=new FamiliarFlight();
        readonly Collider2D[] bodies=new Collider2D[32];
        readonly HealthManager[] struck=new HealthManager[32];
        readonly RaycastHit2D[] walls=new RaycastHit2D[4];
        Collider2D locked;
        HealthManager target;
        float scan;
        Camera camera;
        float Range;
        internal void Clear(){
            locked=null;target=null;camera=null;scan=0;Flight.Reset();
            System.Array.Clear(bodies,0,bodies.Length);System.Array.Clear(struck,0,struck.Length);
        }
        static HealthManager Owner(HealthManager h)=>h && h.IsPartOfSendToTarget && h.SendDamageTo?h.SendDamageTo:h;
        static bool Registered(HealthManager actor){
            var active=HealthManager.EnumerateActiveEnemies();
            if(active is System.Collections.Generic.List<HealthManager> list)return list.Contains(actor);
            if(active!=null)foreach(var candidate in active)if(candidate==actor)return true;
            return false;
        }
        static bool Live(HealthManager h)=>h && h.isActiveAndEnabled && !h.isDead && h.hp>0 &&
            !h.IsInvincible && h.gameObject.scene.isLoaded && (h.hp<50000 || Registered(h));
        bool Visible(Vector2 a,Vector2 b){
            var filter=new ContactFilter2D{useTriggers=false};
            filter.SetLayerMask(1<<(int)PhysLayers.TERRAIN);
            return (a-b).sqrMagnitude<.0001f || Physics2D.Linecast(a,b,filter,walls)==0;
        }
        bool Candidate(Collider2D c,Vector2 home,out HealthManager enemy,out Vector2 point){
            point=default;enemy=null;
            if(!c || !c.enabled || !c.gameObject.activeInHierarchy || c.gameObject.layer!=(int)PhysLayers.ENEMIES)return false;
            var h=c.GetComponentInParent<HealthManager>();
            if(!h || !h.isActiveAndEnabled || h.isDead || h.IsInvincible || !Live(Owner(h)))return false;
            point=c.ClosestPoint(home);
            if((point-home).sqrMagnitude>Range*Range)return false;
            if(!camera)return false;
            var view=camera.WorldToViewportPoint(point);
            if(view.z<=0 || view.x<0 || view.y<0 || view.x>1 || view.y>1 || !Visible(home,point))return false;
            enemy=h;return true;
        }
        int Query(Vector2 pos,float radius){
            var filter=new ContactFilter2D{useTriggers=true};
            filter.SetLayerMask(1<<(int)PhysLayers.ENEMIES);
            return Physics2D.OverlapCircle(pos,radius,filter,bodies);
        }
        void Find(Vector2 home){
            float best=float.MaxValue;
            int count=Query(home,Range);
            for(int i=0;i<count;i++){
                var c=bodies[i];bodies[i]=null;
                if(!Candidate(c,home,out var h,out var p))continue;
                float d=(p-home).sqrMagnitude;
                if(d>=best)continue;
                best=d;locked=c;target=h;
            }
        }
        void Hit(GameObject source,HealthManager h,int amount,Vector2 at){
            h.Hit(new HitInstance{Source=source,IsFirstHit=true,AttackType=AttackTypes.Nail,
                DamageDealt=amount,Direction=at.x>=Flight.X?0:180,Multiplier=1,MagnitudeMultiplier=1,
                SilkGeneration=HitSilkGeneration.None,IsHeroDamage=true,IsNailTag=false});
        }
        void Apply(GameObject source,Vector2 home,int beat){
            int kind=Flight.Kind;
            Vector2 pet=new Vector2(Flight.X,Flight.Y),aim=new Vector2(Flight.AimX,Flight.AimY);
            if(Flight.CeremonyOnly || !Visible(pet,aim) || (home-aim).sqrMagnitude>Range*Range)return;
            if(!Flight.Finisher && (kind==2 || kind==3)){
                if(Candidate(locked,home,out var h,out var point) && h==target && (point-aim).sqrMagnitude<.64f)
                    Hit(source,h,Flight.Power,point);
                return;
            }
            float radius=Flight.Radius;
            int count=Query(aim,radius),unique=0;
            for(int i=0;i<count;i++){
                var c=bodies[i];bodies[i]=null;
                if(!Candidate(c,home,out var h,out _) || !Visible(aim,c.ClosestPoint(aim)))continue;
                var owner=Owner(h);bool done=false;
                for(int j=0;j<unique;j++)if(struck[j]==owner){done=true;break;}
                if(done)continue;
                struck[unique++]=owner;
                Hit(source,h,Flight.Power,aim);
            }
            for(int i=0;i<unique;i++)struck[i]=null;
        }
        // Stay on the hero's side of terrain. Slide along a clear axis before collapsing to the tether.
        Vector2 Constrain(Vector2 home,Vector2 wanted,float leash){
            if(Visible(home,wanted))return wanted;
            // Prefer overhead clearance to the hero's chest in a narrow passage.
            Vector2 up=new Vector2(home.x,home.y+System.Math.Min(2.85f,leash)-.15f);
            if(Visible(home,up))return up;
            Vector2 across=new Vector2(wanted.x,home.y);
            return Visible(home,across)?across:home;
        }
        internal void Step(HeroController hero,GameObject source,FxConfig fx,AstralPose p,float dt,Divinity divine=null){
            int kind=fx.Partner(divine?.Form??fx.Form);
            if(Flight.Kind!=kind)Clear();
            if(kind==0)return;
            var pact=fx.Pact;
            Range=pact.Search;
            Flight.Set(pact,divine?.State??-1,divine?.Resonance??0,divine?.Sleep??0);
            if(p.Rehearsal){
                bool spar=p.Danger || (divine?.Rest??0)<.1f;
                Flight.Advance(kind,p,dt,spar,p.X+2.32f,p.Y+.26f);
                if(spar)Flight.Target(p);
                return;
            }
            var gm=GameManager.UnsafeInstance;
            bool battle=!pact.Has(PactOptions.Passive) && fx.Preview==0 && !Plugin.BlockCompanion && dt>0 && Application.isFocused && gm &&
                !gm.isPaused && gm.GameState==GameState.PLAYING && !hero.controlReqlinquished && hero.acceptingInput &&
                hero.playerData!=null && !hero.playerData.atBench && !hero.playerData.isInventoryOpen;
            var home=new Vector2(p.X,p.Y+.15f);
            if(!battle){
                locked=null;target=null;scan=0;
                if(Flight.Casting)Flight.Cancel();
                Flight.Suppress();
                Flight.Advance(kind,p,dt,false,0,0,fx.Preview==0?liveClock:null,Time.time);
                if(dt>0 && Application.isFocused && gm && !gm.isPaused){
                    var idle=Constrain(home,new Vector2(Flight.X,Flight.Y),pact.Leash);
                    Flight.MoveTo(idle.x,idle.y);
                }
                return;
            }
            if((scan-=dt)<=0){
                camera=Camera.main;
                scan=.14f;
                if(!Candidate(locked,home,out var h,out _) || h!=target){
                    if(Flight.Casting && !Flight.CeremonyOnly)Flight.Cancel();
                    target=null;locked=null;Find(home);
                }
            }
            bool aim=locked && locked.enabled && target && Live(Owner(target));
            Vector2 point=aim?locked.ClosestPoint(home):home;
            int hit=Flight.Advance(kind,p,dt,aim,point.x,point.y,liveClock,Time.time);
            var clear=Constrain(home,new Vector2(Flight.X,Flight.Y),pact.Leash);
            Flight.MoveTo(clear.x,clear.y);
            if(hit>0 && aim)Apply(source,home,hit);
        }
    }
}
