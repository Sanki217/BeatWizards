using System;
using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace BeatWizards.Editor
{
    public static class PrototypeSetup
    {
        public const string ScenePath = "Assets/BeatWizards/Scenes/BeatWizards.unity";
        private static TMP_FontAsset font;
        public static void SetupBatch() { EditorAutomation.ConfigurePlayer(); CreateMissing(); }
        public static void RepairLayoutAndBuild()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                GameFlow flow = root.GetComponent<GameFlow>(); if (!flow) continue;
                VerticalLayoutGroup layout = flow.ui.body.GetComponentInParent<VerticalLayoutGroup>();
                layout.childControlWidth = true; layout.childForceExpandWidth = true;
            }
            EditorSceneManager.SaveScene(scene); BuildWindows();
        }
        [MenuItem("Beat Wizards/Create Missing Prototype Content")]
        public static void CreateMissing()
        {
            foreach (string folder in new[]{"Data","Prefabs","Placeholders","Scenes"}) Directory.CreateDirectory(ContentSeeds.Root+"/"+folder);
            if (!AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"))
            {
                string package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly).resolvedPath;
                AssetDatabase.ImportPackage(package+"/Package Resources/TMP Essential Resources.unitypackage",false);
            }
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            Sprite square=Square(); Enemy enemy=EnemyPrefab(square); GameConfig config=ContentSeeds.Create(enemy,square);
            SpriteRenderer effect=EffectPrefab(square); TextMeshPro text=TextPrefab(); BossProjectile projectile=ProjectilePrefab(square);
            InputActionAsset actions=InputAsset(); AudioClip click=Tone("Click",880,.08),accent=Tone("Accent",1320,.11);
            if(!File.Exists(ScenePath)) CreateScene(config,square,effect,text,projectile,actions,click,accent);
            FillMissingSprites(square,config);
            List<EditorBuildSettingsScene> scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if(!scenes.Exists(scene=>scene.path==ScenePath)){scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=scenes.ToArray();}
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();Debug.Log("Beat Wizards: missing content created; existing values and scene preserved.");
        }
        private static Sprite Square()
        {
            string path=ContentSeeds.Root+"/Placeholders/Square.png";
            if(!File.Exists(path))
            {
                Texture2D texture=new Texture2D(16,16);Color[] pixels=new Color[256];for(int i=0;i<pixels.Length;i++)pixels[i]=Color.white;
                texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
                TextureImporter importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            if(!AssetDatabase.LoadAssetAtPath<Sprite>(path)){TextureImporter importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();}
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static void FillMissingSprites(Sprite square,GameConfig config)
        {
            foreach(EnemyData enemy in config.enemies)if(!enemy.sprite){enemy.sprite=square;EditorUtility.SetDirty(enemy);}
            foreach(EnemyData enemy in config.bosses)if(!enemy.sprite){enemy.sprite=square;EditorUtility.SetDirty(enemy);}
            foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{ContentSeeds.Root+"/Prefabs"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);GameObject prefab=PrefabUtility.LoadPrefabContents(path);bool changed=false;
                foreach(SpriteRenderer renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))if(!renderer.sprite){renderer.sprite=square;changed=true;}
                if(changed)PrefabUtility.SaveAsPrefabAsset(prefab,path);PrefabUtility.UnloadPrefabContents(prefab);
            }
            Scene scene=EditorSceneManager.OpenScene(ScenePath);bool sceneChanged=false;
            foreach(GameObject root in scene.GetRootGameObjects())foreach(SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))if(!renderer.sprite){renderer.sprite=square;sceneChanged=true;}
            foreach(GameObject root in scene.GetRootGameObjects())
            {
                GameFlow flow=root.GetComponent<GameFlow>();
                if(flow&&!root.GetComponent<DevelopmentSmoke>()){root.AddComponent<DevelopmentSmoke>().flow=flow;sceneChanged=true;}
                if(flow)
                {
                    UnityEngine.UI.ScrollRect scroll=flow.ui.body.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                    if(scroll&&!scroll.GetComponent<Image>()){Image surface=scroll.gameObject.AddComponent<Image>();surface.color=Color.clear;sceneChanged=true;}
                }
            }
            if(sceneChanged)EditorSceneManager.SaveScene(scene);
        }
        private static SpriteRenderer Sprite(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size,Color color,int order=0)
        {
            GameObject go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=new Vector3(size.x,size.y,1);
            SpriteRenderer renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.color=color;renderer.sortingOrder=order;return renderer;
        }
        private static Enemy EnemyPrefab(Sprite square)
        {
            string path=ContentSeeds.Root+"/Prefabs/Enemy.prefab";Enemy existing=AssetDatabase.LoadAssetAtPath<Enemy>(path);if(existing)return existing;
            GameObject go=new GameObject("Enemy");Enemy enemy=go.AddComponent<Enemy>();enemy.hitbox=go.AddComponent<CircleCollider2D>();enemy.hitbox.isTrigger=true;
            enemy.body=Sprite("Visual (art scale only)",go.transform,square,Vector2.zero,Vector2.one,Color.white);enemy.visual=enemy.body.transform;
            enemy.healthBack=Sprite("HP Background",go.transform,square,new Vector2(0,1.3f),new Vector2(1,.08f),Color.black,20);
            enemy.healthFill=Sprite("HP Fill",enemy.healthBack.transform,square,Vector2.zero,Vector2.one,Color.green,21);
            GameObject prefab=PrefabUtility.SaveAsPrefabAsset(go,path);UnityEngine.Object.DestroyImmediate(go);return prefab.GetComponent<Enemy>();
        }
        private static SpriteRenderer EffectPrefab(Sprite square)
        {string path=ContentSeeds.Root+"/Prefabs/Effect.prefab";SpriteRenderer existing=AssetDatabase.LoadAssetAtPath<SpriteRenderer>(path);if(existing)return existing;SpriteRenderer sprite=Sprite("Effect",null,square,Vector2.zero,Vector2.one,Color.white,50);GameObject prefab=PrefabUtility.SaveAsPrefabAsset(sprite.gameObject,path);UnityEngine.Object.DestroyImmediate(sprite.gameObject);return prefab.GetComponent<SpriteRenderer>();}
        private static TextMeshPro TextPrefab()
        {string path=ContentSeeds.Root+"/Prefabs/DamageNumber.prefab";TextMeshPro existing=AssetDatabase.LoadAssetAtPath<TextMeshPro>(path);if(existing)return existing;GameObject go=new GameObject("DamageNumber");TextMeshPro text=go.AddComponent<TextMeshPro>();text.font=font;text.fontSize=3;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(3,1);text.GetComponent<MeshRenderer>().sortingOrder=100;GameObject prefab=PrefabUtility.SaveAsPrefabAsset(go,path);UnityEngine.Object.DestroyImmediate(go);return prefab.GetComponent<TextMeshPro>();}
        private static BossProjectile ProjectilePrefab(Sprite square)
        {string path=ContentSeeds.Root+"/Prefabs/BossProjectile.prefab";BossProjectile existing=AssetDatabase.LoadAssetAtPath<BossProjectile>(path);if(existing)return existing;SpriteRenderer sprite=Sprite("Boss Projectile",null,square,Vector2.zero,Vector2.one,Color.white,30);BossProjectile projectile=sprite.gameObject.AddComponent<BossProjectile>();projectile.body=sprite;GameObject prefab=PrefabUtility.SaveAsPrefabAsset(sprite.gameObject,path);UnityEngine.Object.DestroyImmediate(sprite.gameObject);return prefab.GetComponent<BossProjectile>();}
        private static InputActionAsset InputAsset()
        {
            string path=ContentSeeds.Root+"/Data/Controls.inputactions";InputActionAsset existing=AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);if(existing)return existing;
            InputActionAsset asset=ScriptableObject.CreateInstance<InputActionAsset>();InputActionMap map=new InputActionMap("Gameplay");asset.AddActionMap(map);
            string[] elements={"q","w","e","r"},categories={"a","s","d","f"};
            for(int i=0;i<4;i++){map.AddAction("Element"+i,InputActionType.Button,"<Keyboard>/"+elements[i]);map.AddAction("Category"+i,InputActionType.Button,"<Keyboard>/"+categories[i]);}
            map.AddAction("Cast",InputActionType.Button,"<Mouse>/leftButton");map.AddAction("Pause",InputActionType.Button,"<Keyboard>/escape");map.AddAction("Calibrate",InputActionType.Button,"<Keyboard>/space");
            File.WriteAllText(path,asset.ToJson());UnityEngine.Object.DestroyImmediate(asset);AssetDatabase.ImportAsset(path);return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        }
        private static AudioClip Tone(string name,double frequency,double duration)
        {
            string path=ContentSeeds.Root+"/Placeholders/"+name+".wav";
            if(!File.Exists(path))
            {
                const int rate=44100;int length=(int)(rate*duration);
                using(BinaryWriter writer=new BinaryWriter(File.Create(path)))
                {writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+length*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(length*2);for(int i=0;i<length;i++)writer.Write((short)(Math.Sin(2*Math.PI*frequency*i/rate)*Math.Exp(-4.0*i/length)*short.MaxValue*.8));}
                AssetDatabase.ImportAsset(path);
            }return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        private static AudioSource Audio(string name,Transform parent,AudioClip clip=null)
        {GameObject go=new GameObject(name);go.transform.SetParent(parent);AudioSource source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.clip=clip;return source;}
        private static void CreateScene(GameConfig config,Sprite square,SpriteRenderer effect,TextMeshPro text,BossProjectile projectile,InputActionAsset actions,AudioClip click,AudioClip accent)
        {
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            GameObject root=new GameObject("Beat Wizards");GameFlow flow=root.AddComponent<GameFlow>();flow.config=config;
            flow.clock=root.AddComponent<BeatClock>();flow.rhythm=root.AddComponent<Rhythm>();flow.stats=root.AddComponent<PlayerStats>();flow.caster=root.AddComponent<SpellCaster>();flow.combat=root.AddComponent<Combat>();flow.waves=root.AddComponent<WaveManager>();flow.shop=root.AddComponent<Shop>();flow.progress=root.AddComponent<Progress>();flow.music=root.AddComponent<MusicController>();flow.input=root.AddComponent<InputController>();flow.effects=root.AddComponent<Effects>();flow.ui=root.AddComponent<GameUI>();
            flow.stats.config=config;flow.rhythm.config=config;flow.rhythm.clock=flow.clock;flow.rhythm.stats=flow.stats;
            flow.caster.flow=flow;flow.combat.flow=flow;flow.combat.config=config;flow.waves.flow=flow;flow.shop.flow=flow;flow.progress.flow=flow;flow.music.flow=flow;flow.input.flow=flow;flow.effects.flow=flow;flow.ui.flow=flow;
            flow.input.actions=actions;flow.effects.shapePrefab=effect;flow.effects.textPrefab=text;flow.waves.projectilePrefab=projectile;
            flow.waves.enemyRoot=new GameObject("Enemies (pooled)").transform;
            GameObject cameraGo=new GameObject("Main Camera");cameraGo.tag="MainCamera";flow.gameCamera=cameraGo.AddComponent<Camera>();flow.gameCamera.orthographic=true;flow.gameCamera.orthographicSize=config.presentation.cameraSize;flow.gameCamera.backgroundColor=new Color(.065f,.08f,.13f);flow.gameCamera.clearFlags=CameraClearFlags.SolidColor;cameraGo.AddComponent<AudioListener>();cameraGo.transform.position=config.presentation.cityCamera;
            Sprite("Ground",null,square,new Vector2(0,-.8f),new Vector2(40,1.6f),new Color(.14f,.22f,.18f),-500);
            SpriteRenderer wall=Sprite("Defensive Wall",null,square,new Vector2(0,.8f),new Vector2(.65f,3.2f),new Color(.48f,.5f,.56f),-200);
            flow.wall=wall.gameObject.AddComponent<Wall>();flow.wall.config=config;flow.wall.stats=flow.stats;flow.wall.flow=flow;flow.wall.clock=flow.clock;
            flow.wall.shieldVisual=Sprite("Ice Barrier",null,square,new Vector2(.4f,1.3f),new Vector2(.2f,3.8f),new Color(.3f,.8f,1,.6f),40);flow.wall.shieldVisual.enabled=false;
            flow.mageVisual=Sprite("Mage",null,square,new Vector2(0,2.8f),new Vector2(.7f,.9f),new Color(.65f,.4f,.9f),10);
            flow.caster.muzzle=new GameObject("Spell Origin").transform;flow.caster.muzzle.position=new Vector3(.4f,3,0);
            flow.caster.obstacleVisual=Sprite("Temporary Stone Wall",null,square,Vector2.zero,Vector2.one,new Color(.5f,.4f,.3f),5);flow.caster.obstacleVisual.enabled=false;
            flow.caster.aimMarker=Sprite("Aim",null,square,Vector2.zero,new Vector2(.2f,.2f),Color.white,60);flow.caster.aimMarker.enabled=false;
            for(int i=0;i<5;i++)Sprite("Gimsgil House "+i,null,square,new Vector2(-3-i*3,1),new Vector2(2,2+i%2),new Color(.2f+i*.03f,.23f,.31f),-400);
            GameObject city=new GameObject("Gimsgil Townsfolk");CityAmbient ambient=city.AddComponent<CityAmbient>();ambient.flow=flow;ambient.people=new Transform[3];ambient.labels=new TextMeshPro[3];
            for(int i=0;i<3;i++){ambient.people[i]=Sprite("Townsfolk "+i,city.transform,square,new Vector2(-4-i*3,.5f),new Vector2(.5f,1),new Color(.6f,.55f,.4f),0).transform;GameObject label=new GameObject("Ambient speech");label.transform.SetParent(ambient.people[i]);label.transform.localPosition=new Vector3(0,1.5f,0);TextMeshPro tmp=label.AddComponent<TextMeshPro>();tmp.font=font;tmp.fontSize=2;tmp.alignment=TextAlignmentOptions.Center;tmp.rectTransform.sizeDelta=new Vector2(5,2);ambient.labels[i]=tmp;}
            flow.music.click=click;flow.music.accent=accent;flow.music.clicks=new AudioSource[8];for(int i=0;i<8;i++)flow.music.clicks[i]=Audio("Click voice "+i,root.transform);
            flow.music.effects=Audio("Spell audio",root.transform);flow.music.layers=new AudioSource[4];for(int i=0;i<4;i++)flow.music.layers[i]=Audio("Music stem "+i,root.transform);
            flow.music.bossLayer=Audio("Boss stem",root.transform);flow.music.overdriveLayer=Audio("Overdrive stem",root.transform);flow.music.cityLayer=Audio("City stem",root.transform);
            GameObject events=new GameObject("EventSystem");flow.input.eventSystem=events.AddComponent<EventSystem>();events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            BuildUI(flow.ui);
            root.AddComponent<PrototypeDebug>().flow=flow;
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
        {GameObject go=new GameObject(name,typeof(RectTransform));RectTransform rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;}
        private static Image Panel(string name,Transform parent,Vector2 min,Vector2 max,Color color,bool raycast=true)
        {Image image=Rect(name,parent,min,max).gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=raycast;return image;}
        private static TMP_Text Label(string name,Transform parent,Vector2 min,Vector2 max,float size=22)
        {TextMeshProUGUI label=Rect(name,parent,min,max).gameObject.AddComponent<TextMeshProUGUI>();label.font=font;label.fontSize=size;label.color=new Color(.9f,.93f,1);label.text=name;label.raycastTarget=false;label.textWrappingMode=TextWrappingModes.Normal;return label;}
        private static Button Button(string name,Transform parent,Vector2 min,Vector2 max,out TMP_Text label)
        {Image image=Panel(name,parent,min,max,new Color(.16f,.23f,.34f));Button button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;label=Label(name,image.transform,new Vector2(.03f,.02f),new Vector2(.97f,.98f),21);label.alignment=TextAlignmentOptions.Center;return button;}
        private static Slider Slider(string name,Transform parent,Vector2 min,Vector2 max)
        {
            RectTransform root=Rect(name,parent,min,max);Label(name,root,new Vector2(0,0),new Vector2(.35f,1),18);
            Image track=Panel("Track",root,new Vector2(.38f,.4f),new Vector2(1,.6f),new Color(.2f,.3f,.4f));
            Image handle=Panel("Handle",root,new Vector2(.38f,0),new Vector2(.42f,1),Color.white);handle.rectTransform.sizeDelta=new Vector2(16,0);
            Slider slider=root.gameObject.AddComponent<Slider>();slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.minValue=0;slider.maxValue=1;return slider;
        }
        private static Toggle Toggle(string name,Transform parent,Vector2 min,Vector2 max)
        {RectTransform root=Rect(name,parent,min,max);Image background=Panel("Box",root,Vector2.zero,new Vector2(.12f,1),new Color(.2f,.3f,.4f));Image check=Panel("Check",background.transform,new Vector2(.15f,.15f),new Vector2(.85f,.85f),Color.cyan);Label(name,root,new Vector2(.16f,0),Vector2.one,18);Toggle toggle=root.gameObject.AddComponent<Toggle>();toggle.targetGraphic=background;toggle.graphic=check;return toggle;}
        private static void BuildUI(GameUI ui)
        {
            GameObject canvasGo=new GameObject("UI",typeof(RectTransform));Canvas canvas=canvasGo.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;CanvasScaler scaler=canvasGo.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;canvasGo.AddComponent<GraphicRaycaster>();
            ui.safeArea=Rect("Safe Area",canvas.transform,Vector2.zero,Vector2.one);
            ui.overdriveTint=Panel("Overdrive glow",ui.safeArea,Vector2.zero,Vector2.one,new Color(.4f,.2f,.8f,0),false);
            ui.hud=Label("HUD",ui.safeArea,new Vector2(.12f,.88f),new Vector2(.88f,.99f),23);ui.hud.alignment=TextAlignmentOptions.Center;
            ui.notification=Label("Notifications",ui.safeArea,new Vector2(.12f,.01f),new Vector2(.88f,.07f),20);ui.notification.alignment=TextAlignmentOptions.Center;
            ui.combatPanel=Rect("Combat controls",ui.safeArea,Vector2.zero,Vector2.one).gameObject;
            ui.elementButtons=new Button[4];ui.categoryButtons=new Button[4];ui.elementLabels=new TMP_Text[4];ui.categoryLabels=new TMP_Text[4];
            for(int i=0;i<4;i++)
            {float y=.68f-i*.145f;ui.elementButtons[i]=Button(((Element)i).ToString(),ui.combatPanel.transform,new Vector2(.01f,y),new Vector2(.115f,y+.12f),out ui.elementLabels[i]);ui.elementButtons[i].image.color=Color.Lerp(ui.flow.config.presentation.elementColors[i],Color.black,.45f);ui.categoryButtons[i]=Button(((Category)i).ToString(),ui.combatPanel.transform,new Vector2(.885f,y),new Vector2(.99f,y+.12f),out ui.categoryLabels[i]);}
            RectTransform beat=Rect("Beat lane",ui.combatPanel.transform,new Vector2(.28f,.09f),new Vector2(.72f,.14f));beat.gameObject.AddComponent<RectMask2D>();
            ui.beatTicks=new RectTransform[9];for(int i=0;i<9;i++){Image tick=Panel("Beat "+i,beat,new Vector2(.5f,.2f),new Vector2(.5f,.8f),Color.cyan,false);tick.rectTransform.sizeDelta=new Vector2(8,0);ui.beatTicks[i]=tick.rectTransform;}
            Panel("Hit marker",beat,new Vector2(.497f,0),new Vector2(.503f,1),Color.white,false);
            ui.shopPanel=Panel("City Shop",ui.safeArea,new Vector2(.08f,.12f),new Vector2(.92f,.86f),new Color(.06f,.08f,.13f,.96f)).gameObject;
            ui.shopHeading=Label("Gimsgil",ui.shopPanel.transform,new Vector2(.03f,.88f),new Vector2(.97f,.98f),30);
            ui.shopStats=Label("Run modifiers",ui.shopPanel.transform,new Vector2(.03f,.08f),new Vector2(.97f,.28f),17);
            ui.buyButtons=new Button[4];ui.lockButtons=new Button[4];ui.offerLabels=new TMP_Text[4];ui.buyLabels=new TMP_Text[4];ui.lockLabels=new TMP_Text[4];
            for(int i=0;i<4;i++)
            {float x=.025f+i*.245f;Image card=Panel("Offer "+i,ui.shopPanel.transform,new Vector2(x,.42f),new Vector2(x+.23f,.85f),new Color(.1f,.15f,.23f));ui.offerLabels[i]=Label("Offer",card.transform,new Vector2(.05f,.3f),new Vector2(.95f,.95f),21);ui.buyButtons[i]=Button("Buy",card.transform,new Vector2(.05f,.04f),new Vector2(.95f,.15f),out ui.buyLabels[i]);ui.lockButtons[i]=Button("Lock",card.transform,new Vector2(.05f,.17f),new Vector2(.95f,.28f),out ui.lockLabels[i]);}
            ui.reroll=Button("Reroll",ui.shopPanel.transform,new Vector2(.03f,.31f),new Vector2(.25f,.40f),out ui.rerollLabel);
            ui.repairPartial=Button("Repair 10%",ui.shopPanel.transform,new Vector2(.27f,.31f),new Vector2(.49f,.40f),out _);
            ui.repairFull=Button("Repair full",ui.shopPanel.transform,new Vector2(.51f,.31f),new Vector2(.73f,.40f),out _);
            ui.startWave=Button("Start next wave",ui.shopPanel.transform,new Vector2(.75f,.31f),new Vector2(.97f,.40f),out _);
            ui.modal=Panel("Menu",ui.safeArea,new Vector2(.15f,.13f),new Vector2(.85f,.86f),new Color(.055f,.075f,.12f,.98f)).gameObject;
            ui.heading=Label("BEAT WIZARDS",ui.modal.transform,new Vector2(.04f,.86f),new Vector2(.96f,.97f),38);
            RectTransform viewport=Rect("Scrollable copy",ui.modal.transform,new Vector2(.04f,.12f),new Vector2(.48f,.83f));viewport.gameObject.AddComponent<RectMask2D>();ScrollRect scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.viewport=viewport;
            RectTransform content=Rect("Copy",viewport,new Vector2(0,1),Vector2.one);content.pivot=new Vector2(.5f,1);ui.body=Label("Body",content,Vector2.zero,Vector2.one,23);ContentSizeFitter fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;VerticalLayoutGroup layout=content.gameObject.AddComponent<VerticalLayoutGroup>();layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.childControlWidth=true;layout.childForceExpandWidth=true;scroll.content=content;
            ui.actionButtons=new Button[12];ui.actionLabels=new TMP_Text[12];
            for(int i=0;i<12;i++){float y=.78f-i*.062f;ui.actionButtons[i]=Button("Action "+i,ui.modal.transform,new Vector2(.53f,y),new Vector2(.96f,y+.055f),out ui.actionLabels[i]);}
            ui.settingsPanel=Panel("Settings controls",ui.modal.transform,new Vector2(.04f,.1f),new Vector2(.49f,.68f),new Color(.07f,.1f,.15f)).gameObject;
            ui.masterSlider=Slider("Master",ui.settingsPanel.transform,new Vector2(.03f,.88f),new Vector2(.97f,.97f));ui.musicSlider=Slider("Music",ui.settingsPanel.transform,new Vector2(.03f,.76f),new Vector2(.97f,.85f));ui.effectsSlider=Slider("Effects",ui.settingsPanel.transform,new Vector2(.03f,.64f),new Vector2(.97f,.73f));
            ui.latencyLabel=Label("Latency",ui.settingsPanel.transform,new Vector2(.03f,.52f),new Vector2(.97f,.61f),17);ui.latencySlider=Slider("Offset ms",ui.settingsPanel.transform,new Vector2(.03f,.4f),new Vector2(.97f,.49f));
            ui.flashesToggle=Toggle("Flashes",ui.settingsPanel.transform,new Vector2(.03f,.29f),new Vector2(.48f,.37f));ui.shakeToggle=Toggle("Shake",ui.settingsPanel.transform,new Vector2(.52f,.29f),new Vector2(.97f,.37f));ui.numbersToggle=Toggle("Damage text",ui.settingsPanel.transform,new Vector2(.03f,.16f),new Vector2(.48f,.24f));ui.metronomeToggle=Toggle("Metronome",ui.settingsPanel.transform,new Vector2(.52f,.16f),new Vector2(.97f,.24f));
            ui.pause=Button("Pause",ui.safeArea,new Vector2(.91f,.92f),new Vector2(.99f,.98f),out _);
        }
        [MenuItem("Beat Wizards/Build Windows Prototype")]
        public static void BuildWindows()
        {
            Directory.CreateDirectory("Builds/Windows");
            UnityEditor.Build.Reporting.BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{ScenePath},locationPathName="Builds/Windows/Beat Wizards.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development });
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Windows build failed: "+report.summary.result);
            Debug.Log("Beat Wizards Windows build succeeded: "+report.summary.totalSize+" bytes");
        }
    }
}
