#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using NightCast.Core;
using NightCast.Core.Events;
using NightCast.Runtime;
using NightCast.Runtime.Fishing;

public static class SetupHelper
{
    [MenuItem("CLI/Setup And Play")]
    public static void SetupAndPlay()
    {
        EnsureBootstrapperInScene();
        EnsureSceneInBuildSettings("Assets/scene1.unity");
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.isPlaying = true;
    }

    /// <summary>
    /// Metodo ejecutable desde Unity CLI (-executeMethod SetupHelper.VerifyProjectAndSetup)
    /// para validar compilacion, carga de recursos Art/Audio y logica Core en modo batch.
    /// </summary>
    public static void VerifyProjectAndSetup()
    {
        Debug.Log("[NightCast Verify] Iniciando verificacion integral del proyecto...");

        // 1. Abrir scene1.unity, registrar en Build Settings y verificar Zero-Inspector Wiring
        var scene = EditorSceneManager.OpenScene("Assets/scene1.unity", OpenSceneMode.Single);
        EnsureBootstrapperInScene();
        EnsureSceneInBuildSettings("Assets/scene1.unity");
        EditorSceneManager.SaveScene(scene);

        // 2. Verificar que todos los sprites del catalogo y escenarios existen en Resources/Art/
        int missingSprites = 0;
        string[] coreBgs = {
            "Art/portada", "Art/bg_playa", "Art/bg_espigon", "Art/bg_acantilados",
            "Art/bg_kayak", "Art/bg_puerto", "Art/bg_amanecer", "Art/bg_mapa",
            "Art/pescador", "Art/pescador_portrait", "Art/mateo", "Art/kayak"
        };
        foreach (var path in coreBgs)
        {
            if (UIHelper.LoadSprite(path, false) == null)
            {
                Debug.LogError("[NightCast Verify] MISSING SPRITE: " + path);
                missingSprites++;
            }
        }
        foreach (var r in GameCatalog.Rods) if (UIHelper.LoadSprite(r.spriteName, true) == null) { Debug.LogError("MISSING: " + r.spriteName); missingSprites++; }
        foreach (var r in GameCatalog.Reels) if (UIHelper.LoadSprite(r.spriteName, true) == null) { Debug.LogError("MISSING: " + r.spriteName); missingSprites++; }
        foreach (var l in GameCatalog.Lines) if (UIHelper.LoadSprite(l.spriteName, true) == null) { Debug.LogError("MISSING: " + l.spriteName); missingSprites++; }
        foreach (var b in GameCatalog.Baits) if (UIHelper.LoadSprite(b.spriteName, true) == null) { Debug.LogError("MISSING: " + b.spriteName); missingSprites++; }
        foreach (var s in GameCatalog.Species) if (UIHelper.LoadSprite(s.spriteName, true) == null) { Debug.LogError("MISSING: " + s.spriteName); missingSprites++; }

        // 3. Verificar que todos los clips de audio y voces existen en Resources/Audio/
        int missingAudio = 0;
        string[] clips = {
            "Audio/music_lofi_night", "Audio/music_boss_tension",
            "Audio/amb_waves_calm", "Audio/amb_storm_sea",
            "Audio/sfx_thunder", "Audio/sfx_cast", "Audio/sfx_bite_alert",
            "Audio/sfx_hook_perfect", "Audio/sfx_jerk", "Audio/sfx_catch_fanfare",
            "Audio/sfx_boss_fanfare", "Audio/sfx_line_snap", "Audio/sfx_rod_break",
            "Audio/sfx_cut_line", "Audio/sfx_sonar_ping", "Audio/sfx_coin_shop",
            "Audio/sfx_splash_jump",
            "Audio/voice_prologue", "Audio/voice_prologue_2", "Audio/voice_prologue_3",
            "Audio/voice_mateo_intro", "Audio/voice_mateo_broken",
            "Audio/voice_mateo_level2", "Audio/voice_mateo_level3", "Audio/voice_mateo_level4",
            "Audio/voice_mateo_epilogue"
        };
        foreach (var c in clips)
        {
            AudioClip ac = Resources.Load<AudioClip>(c);
            if (ac == null || ac.length <= 0.05f)
            {
                Debug.LogError("[NightCast Verify] MISSING OR EMPTY AUDIO: " + c);
                missingAudio++;
            }
        }

        // 4. Smoke tests de Core (Fisicas, FSM IA, Estrategias, EventBus, Sonda y Economia)
        var rng = new SystemRandomProvider(7);
        var player = PlayerState.CreateDefault();
        var eco = new EconomyService();
        var phys = new FishingPhysics();
        float t = phys.CalculateTension(40f, 0.5f, 20f, 22f);
        if (Mathf.Abs(t - 18f) > 0.01f) Debug.LogError("[NightCast Verify] Tension formula mismatch: " + t);

        // Proteccion dt clamp ante picos de frame
        var spikeState = phys.EvaluateTension(200f, 200f, 100f, 0.5f, false, false, 5.0f);
        if (spikeState == FishingPhysics.TensionState.LineBroken)
        {
            Debug.LogError("[NightCast Verify] dt clamp check failed.");
        }

        // FishAI modular + ForceBite
        var ai = new FishAI(GameCatalog.GetSpecies("fish_dorada"), WeatherType.Despejado, 0f, false, 0f, false, rng);
        ai.ForceBite();
        if (ai.CurrentState != FishAI.FSMState.Bite || !ai.TryHook(out _))
        {
            Debug.LogError("[NightCast Verify] FishAI ForceBite/TryHook failed.");
        }

        // EventBus registro/desuscripcion
        int evtCount = 0;
        var binding = new EventBinding<PlaySfxEvent>(_ => evtCount++);
        EventBus<PlaySfxEvent>.Register(binding);
        EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_cast", 1f, 1f));
        EventBus<PlaySfxEvent>.Deregister(binding);
        EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_cast", 1f, 1f));
        if (evtCount != 1) Debug.LogError("[NightCast Verify] EventBus register/deregister failed.");

        // SonarController
        var sonar = new SonarController();
        sonar.ResetForSession();
        if (!sonar.TryFindMarkUnderKayak(410f, out bool isBossMark) || !isBossMark)
        {
            Debug.LogError("[NightCast Verify] SonarController boss hit check failed.");
        }

        var stats = new NightSessionStats();
        var res = eco.SellCapture(player, GameCatalog.GetSpecies("boss_sargo"), 4.2f, stats);
        if (res.moneyEarned <= 0 || !player.defeatedBossIds.Contains("boss_sargo"))
        {
            Debug.LogError("[NightCast Verify] Economy/Boss kill test failed.");
        }

        // Anti-softlock economico + objetivo dinamico
        var brokePlayer = PlayerState.CreateDefault();
        brokePlayer.dinero = 0;
        brokePlayer.SetRodDurability("rod_basica", 0f);
        brokePlayer.SetBaitStock("bait_tita", 0);
        brokePlayer.SetBaitStock("bait_gambon", 0);
        if (!eco.NeedsEmergencyAid(brokePlayer, out _) || !eco.ApplyEmergencyAid(brokePlayer, out _) ||
            brokePlayer.GetRodDurability("rod_basica") < 99f || brokePlayer.GetBaitStock("bait_tita") < 5)
        {
            Debug.LogError("[NightCast Verify] Anti-softlock aid test failed.");
        }
        if (string.IsNullOrEmpty(eco.GetNextObjectiveText(player)))
        {
            Debug.LogError("[NightCast Verify] Objective text empty.");
        }

        // 5. Instanciar temporalmente GameBootstrapper para validar Zero-Inspector UI sin excepciones
        var testGo = new GameObject("TempVerifyBootstrapper");
        testGo.AddComponent<GameBootstrapper>();
        Object.DestroyImmediate(testGo);
        var leftoverCanvas = GameObject.Find("MainCanvas");
        if (leftoverCanvas != null) Object.DestroyImmediate(leftoverCanvas);
        var leftoverES = GameObject.Find("EventSystem");
        if (leftoverES != null) Object.DestroyImmediate(leftoverES);

        Debug.Log($"[NightCast Verify] COMPLETADO. MissingSprites={missingSprites}, MissingAudio={missingAudio}, Rods={GameCatalog.Rods.Length}, Reels={GameCatalog.Reels.Length}, Lines={GameCatalog.Lines.Length}, Baits={GameCatalog.Baits.Length}, Species={GameCatalog.Species.Length}");

        if (missingSprites > 0 || missingAudio > 0)
        {
            EditorApplication.Exit(1);
        }
    }

    private static void EnsureBootstrapperInScene()
    {
        var existing = Object.FindAnyObjectByType<GameBootstrapper>();
        if (existing == null)
        {
            var go = new GameObject("GameBootstrapper");
            go.AddComponent<GameBootstrapper>();
            Debug.Log("[NightCast Verify] Created GameBootstrapper object in scene1.");
        }
    }

    private static void EnsureSceneInBuildSettings(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes;
        for (int i = 0; i < scenes.Length; i++)
        {
            if (scenes[i].path == scenePath)
            {
                if (!scenes[i].enabled)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes;
                }
                return;
            }
        }
        var updated = new EditorBuildSettingsScene[scenes.Length + 1];
        for (int i = 0; i < scenes.Length; i++) updated[i] = scenes[i];
        updated[scenes.Length] = new EditorBuildSettingsScene(scenePath, true);
        EditorBuildSettings.scenes = updated;
        Debug.Log("[NightCast Verify] Registered scene in EditorBuildSettings: " + scenePath);
    }
}
#endif
