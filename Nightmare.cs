using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Env = global::Environment;
using UObj = UnityEngine.Object;
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]
[assembly: AssemblyTitle("Eyes Nightmare Runtime")]
[assembly: AssemblyCompany("Kibokit")]
namespace Kibokit.Nightmare
{
    public static class Bridge
    {
        public const int DifficultyId=3;
        public const int Target=54;
        public const float Speed=10f;
        public static bool Enabled;
        private static Env scene;
        private static GameObject[] sacks;
        private static AIPath first,second;
        private static Girl firstGirl,secondGirl;
        private static GameObject clone;
        private static bool active;
        private static bool failed;
        private static bool NearPlayer(AIPath a){return a!=null&&a.enabled&&a.playerRealPosition!=null&&a.girlRealPosition!=null&&a.whichFloor(a.playerRealPosition.transform.position)==a.whichFloor(a.girlRealPosition.transform.position)&&Vector3.Distance(a.playerRealPosition.transform.position,a.girlRealPosition.transform.position)<15f;}
        public static bool Selected {get{return Enabled&&object.Equals(Env.difficulty,DifficultyId);}}
        private static void Info(string s){Debug.Log("[Nightmare] "+s);}
        private static void Error(Exception e){Debug.LogError("[Nightmare] "+e);}
        public static void Initialize(){if(Enabled)return;GameObject g=new GameObject("Kibokit.Nightmare");UObj.DontDestroyOnLoad(g);g.AddComponent(typeof(Host));Enabled=true;Info("0.2.0 by Kibokit initialized");}
        private static void AddOption(UIPopupList p){if(p==null)return;foreach(string s in p.items)if(string.Equals(s,"nightmare",StringComparison.OrdinalIgnoreCase))return;p.items.Add("nightmare");}
        public static bool BeforeDifficulty(Difficulty d){if(!Enabled)return true;try{AddOption(d.popuplist);if(Selected&&d.popuplist!=null){d.popuplist.selection="nightmare";return false;}}catch(Exception e){Error(e);}return true;}
        public static bool BeforeSelection(Difficulty d,object selected){if(!Enabled)return true;if(string.Equals(selected as string,"nightmare",StringComparison.OrdinalIgnoreCase)){Env.difficulty=DifficultyId;return false;}return true;}
        public static bool BeforeLegacy(SetDifficulty d){if(!Enabled)return true;try{UIPopupList p=d.GetComponent<UIPopupList>();if(p!=null){AddOption(p);if(Selected){p.selection="nightmare";return false;}}}catch(Exception e){Error(e);}return true;}
        internal static void RefreshMenu(){foreach(UObj o in UObj.FindObjectsOfType(typeof(Difficulty))){Difficulty d=o as Difficulty;if(d!=null)AddOption(d.popuplist);}}
        public static void AfterChat(Chat chat){if(!Selected)return;try{BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;Type t=typeof(Chat);t.GetField("sacks",flags).SetValue(chat,Target);t.GetField("levelName",flags).SetValue(chat,"nightmare");string[] lines=(string[])t.GetField("texts",flags).GetValue(chat);if(lines!=null)for(int i=0;i<lines.Length;i++)if(lines[i]!=null&&lines[i].IndexOf("bags",StringComparison.Ordinal)>=0)lines[i]=lines[i].Replace("20 bags","54 bags").Replace("30 bags","54 bags");}catch(Exception e){Error(e);}}
        public static void BeforeStart(Env e){SplitEye.Stop();active=false;failed=false;scene=null;first=null;second=null;firstGirl=null;secondGirl=null;clone=null;sacks=null;if(!Selected)return;try{scene=e;List<GameObject> list=new List<GameObject>();for(int f=0;f<3;f++)list.AddRange(GameObject.FindGameObjectsWithTag("sack"+f));sacks=list.ToArray();if(sacks.Length!=Target)throw new InvalidOperationException("Expected 54 sack positions, found "+sacks.Length+". Nightmare cannot start safely.");}catch(Exception ex){sacks=null;failed=true;Error(ex);}}
        // Called before the original Start returns AND after optional Speedrun postfixes.
        public static void BeforeStartHooksFinish(Env e){if(!Selected||scene!=e||sacks==null)return;try{ActivateSacks();}catch(Exception ex){Error(ex);}}
        private static void ActivateSacks(){foreach(GameObject s in sacks)if(s!=null)s.SetActive(true);Env.sacks=(GameObject[])sacks.Clone();Env.totalPoints=Target;}
        private static AudioSource CopyAudio(AudioSource from,GameObject to,Dictionary<AudioSource,AudioSource> map){if(from==null)return null;AudioSource a;if(map.TryGetValue(from,out a))return a;a=to.AddComponent<AudioSource>();a.playOnAwake=false;a.clip=from.clip;a.volume=from.volume;a.pitch=from.pitch;a.loop=from.loop;a.panLevel=from.panLevel;a.minDistance=from.minDistance;a.maxDistance=from.maxDistance;a.rolloffMode=from.rolloffMode;a.priority=from.priority;a.dopplerLevel=from.dopplerLevel;a.enabled=from.enabled;map.Add(from,a);return a;}
        private static bool Inside(Transform root,Transform t){while(t!=null){if(t==root)return true;t=t.parent;}return false;}
        private static GameObject Anchor(GameObject source,Transform original,Transform copy,string name){GameObject g=new GameObject(name);g.transform.parent=copy;if(source!=null){g.transform.localPosition=original.InverseTransformPoint(source.transform.position);g.transform.localRotation=Quaternion.Inverse(original.rotation)*source.transform.rotation;}return g;}
        public static void AfterStart(Env e){if(!Selected||scene!=e||sacks==null)return;try{
            ActivateSacks();
            if(active)return;
            if(e.girl==null)throw new InvalidOperationException("Missing original monster");
            first=e.girl.GetComponent<AIPath>();firstGirl=e.girl.GetComponent<Girl>();
            if(first==null||firstGirl==null)throw new InvalidOperationException("Original monster lacks AIPath or Girl");
            Vector3[] positions=(Vector3[])typeof(Env).GetField("girlPositions",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(e);
            if(positions==null||positions.Length!=2)throw new InvalidOperationException("Expected exactly two original monster spawns");
            int original=Vector3.Distance(e.girl.transform.position,positions[0])<=Vector3.Distance(e.girl.transform.position,positions[1])?0:1;
            e.girl.transform.position=positions[original];
            clone=(GameObject)UObj.Instantiate(e.girl,positions[1-original],e.girl.transform.rotation);clone.name="NightmareMonster2";
            if(e.girl.transform.parent!=null)clone.transform.parent=e.girl.transform.parent;
            second=clone.GetComponent<AIPath>();secondGirl=clone.GetComponent<Girl>();
            if(second==null||secondGirl==null)throw new InvalidOperationException("Cloned monster lacks AIPath or Girl");
            if(second.model==null||!Inside(clone.transform,second.model.transform))throw new InvalidOperationException("Monster model is not independent");
            second.girlRealPosition=second.girlRealPosition!=null&&Inside(clone.transform,second.girlRealPosition.transform)?second.girlRealPosition:Anchor(first.girlRealPosition,e.girl.transform,clone.transform,"NightmarePosition");
            if(secondGirl.girl==e.girl)secondGirl.girl=clone;
            if(secondGirl.cameraGirl==null||!Inside(clone.transform,secondGirl.cameraGirl.transform))secondGirl.cameraGirl=Anchor(firstGirl.cameraGirl,e.girl.transform,clone.transform,"NightmareDeathView");
            foreach(Camera camera in clone.GetComponentsInChildren<Camera>(true)){camera.enabled=false;if(camera.gameObject.tag=="MainCamera")camera.gameObject.tag="Untagged";}
            foreach(AudioListener listener in clone.GetComponentsInChildren<AudioListener>(true))listener.enabled=false;
            Dictionary<AudioSource,AudioSource> audio=new Dictionary<AudioSource,AudioSource>();
            if(second.breath==first.breath)second.breath=CopyAudio(first.breath,clone,audio);
            if(second.mmm==first.mmm)second.mmm=CopyAudio(first.mmm,clone,audio);
            if(secondGirl.mmm==firstGirl.mmm)secondGirl.mmm=CopyAudio(firstGirl.mmm,clone,audio);
            if(secondGirl.shout==firstGirl.shout)secondGirl.shout=CopyAudio(firstGirl.shout,clone,audio);
            // Both agents retain their own Seeker, path, hunting state and kill component.
            first.speed=Speed;second.speed=Speed;first.enabled=true;second.enabled=true;
            active=true;Info("Nightmare ready: "+sacks.Length+" sacks, two monsters at "+positions[0]+" and "+positions[1]+", speed 10");
        }catch(Exception ex){if(clone!=null){clone.SetActive(false);UObj.Destroy(clone);}second=null;secondGirl=null;active=false;failed=true;Error(ex);}}
        public static bool BeforeGirl(Girl g){if(!active||!Selected)return true;if(g!=firstGirl&&g!=secondGirl)return true;return !Env.isDead&&!Env.isWin;}
        internal static void UpdateAgents(){if(failed&&Selected&&string.Equals(Application.loadedLevelName,"Game",StringComparison.OrdinalIgnoreCase)){failed=false;Time.timeScale=1f;PauseMenu.isPaused=false;PauseMenu.isMap=false;Info("Returning to Menu because Nightmare setup failed; see preceding error.");Application.LoadLevel("Menu");return;}if(!active||!Selected||scene==null||first==null||second==null)return;first.speed=Speed;second.speed=Speed;if(Env.isDead||Env.isWin){first.enabled=false;second.enabled=false;return;}}
        internal static void LateAgents(){SplitEye.Tick(active&&Selected,scene,first,second);if(!active||!Selected||first==null||second==null)return;UpdateAgents();if(Env.isDead||Env.isWin)return;bool hunting=(first.enabled&&first.isHunting)||(second.enabled&&second.isHunting);if(first.huntingSprite!=null)first.huntingSprite.SetActive(hunting);AIPath.sameFloor=SameFloor(first)||SameFloor(second);AIPath.strangeDistance=NearPlayer(first)||NearPlayer(second);}
        private static bool SameFloor(AIPath a){return a!=null&&a.enabled&&a.playerRealPosition!=null&&a.girlRealPosition!=null&&a.whichFloor(a.playerRealPosition.transform.position)==a.whichFloor(a.girlRealPosition.transform.position);}
    }
    public sealed class Host:MonoBehaviour
    {
        private float nextScan;
        private void Update(){Bridge.UpdateAgents();if(Time.realtimeSinceStartup>=nextScan&&string.Equals(Application.loadedLevelName,"Menu",StringComparison.OrdinalIgnoreCase)){nextScan=Time.realtimeSinceStartup+0.5f;Bridge.RefreshMenu();}}
        private void LateUpdate(){Bridge.LateAgents();}
        private void OnLevelWasLoaded(int level){SplitEye.Stop();}
        private void OnDestroy(){SplitEye.Stop();}
    }
}
