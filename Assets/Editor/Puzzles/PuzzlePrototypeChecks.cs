using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WH1PL4SH.Puzzles.Editor
{
    // Runs against real trigger callbacks and FixedUpdate motion in Play mode.
    // Test fixtures exist only during this run; no test objects are saved into a scene.
    [InitializeOnLoad]
    public static class PuzzlePrototypeChecks
    {
        private const string Prefix = "WH1PL4SH.PuzzleChecks.";
        private static IEnumerator steps;
        private static float resumeAt;
        private static double startedAt;
        private static string runtimeError;
        private static readonly List<string> results = new List<string>();

        [Serializable]
        private sealed class SavedScenes
        {
            public string[] paths;
            public bool[] loaded;
            public int activeIndex;
        }

        static PuzzlePrototypeChecks()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            if (SessionState.GetBool(Prefix + "Complete", false)
                && !EditorApplication.isPlayingOrWillChangePlaymode)
                EditorApplication.delayCall += FinishInEditor;
        }

        [MenuItem("Tools/WH1PL4SH/Run Trigger and Effect Checks")]
        public static void RunInteractive()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before running the checks.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SessionState.SetBool(Prefix + "Batch", false);
            StartRun();
        }

        // Launch with -batchmode -executeMethod WH1PL4SH.Puzzles.Editor.PuzzlePrototypeChecks.RunBatch.
        // Do not add -quit: the checks exit Unity after the asynchronous Play mode run.
        public static void RunBatch()
        {
            SessionState.SetBool(Prefix + "Batch", true);
            StartRun();
        }

        private static void StartRun()
        {
            SceneSetup[] sceneSetup = EditorSceneManager.GetSceneManagerSetup();
            SavedScenes saved = new SavedScenes
            {
                paths = new string[sceneSetup.Length],
                loaded = new bool[sceneSetup.Length]
            };
            for (int i = 0; i < sceneSetup.Length; i++)
            {
                saved.paths[i] = sceneSetup[i].path;
                saved.loaded[i] = sceneSetup[i].isLoaded;
                if (sceneSetup[i].isActive) saved.activeIndex = i;
            }
            SessionState.SetString(Prefix + "Scenes", JsonUtility.ToJson(saved));
            SessionState.SetBool(Prefix + "Complete", false);
            SessionState.SetBool(Prefix + "Requested", true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode
                && SessionState.GetBool(Prefix + "Requested", false))
            {
                results.Clear();
                runtimeError = null;
                startedAt = EditorApplication.timeSinceStartup;
                resumeAt = Time.time;
                steps = RunChecksAfterStartup();
                EditorApplication.update += Tick;
            }
            else if (change == PlayModeStateChange.EnteredEditMode
                && SessionState.GetBool(Prefix + "Complete", false))
            {
                EditorApplication.delayCall += FinishInEditor;
            }
        }

        private static void ObserveLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                runtimeError = message + "\n" + stackTrace;
        }

        private static IEnumerator RunChecksAfterStartup()
        {
            // Let editor services finish their Play mode transition before constructing fixtures.
            // Error monitoring starts before fixture creation and stays active for every assertion.
            yield return 1f;
            Application.logMessageReceived += ObserveLog;
            IEnumerator checks = CheckBehaviour();
            while (checks.MoveNext())
                yield return checks.Current;
        }

        private static void Tick()
        {
            try
            {
                if (runtimeError != null)
                    throw new InvalidOperationException(runtimeError);
                if (EditorApplication.timeSinceStartup - startedAt > 90d)
                    throw new TimeoutException("Play mode checks exceeded 90 seconds.");
                if (Time.time < resumeAt)
                    return;

                if (!steps.MoveNext())
                {
                    Complete(true, "All trigger and effect checks passed.");
                    return;
                }
                resumeAt = Time.time + (float)steps.Current;
            }
            catch (Exception exception)
            {
                Complete(false, exception.ToString());
            }
        }

        private static IEnumerator CheckBehaviour()
        {
            PressurePlateSettings plateSettings = ScriptableObject.CreateInstance<PressurePlateSettings>();
            SetFloat(plateSettings, "releaseDelay", 1f);

            DoorSettings doorSettings = ScriptableObject.CreateInstance<DoorSettings>();
            SetFloat(doorSettings, "travelDistance", 0.5f);
            SetFloat(doorSettings, "moveSpeed", 10f);
            DoorEffect door = CreateEffect<DoorEffect>("Check door", new Vector3(8f, 1f, 8f), doorSettings);
            Rigidbody doorBody = door.GetComponent<Rigidbody>();
            Vector3 closedPosition = doorBody.position;

            CrusherSettings crusherSettings = ScriptableObject.CreateInstance<CrusherSettings>();
            SetFloat(crusherSettings, "travelDistance", 1f);
            SetFloat(crusherSettings, "slamSpeed", 2f);
            SetFloat(crusherSettings, "retractSpeed", 0.5f);
            SetFloat(crusherSettings, "bottomHoldTime", 0.2f);
            SetFloat(crusherSettings, "rearmTime", 0.2f);
            CrusherEffect crusher = CreateEffect<CrusherEffect>("Check crusher", new Vector3(-8f, 3f, 8f), crusherSettings);

            PressurePlateTrigger plate = CreatePlate("Check plate", Vector3.zero, plateSettings, door, crusher);
            PressurePlateTrigger independentPlate = CreatePlate("Independent plate", Vector3.right * 30f, plateSettings);

            GameObject actor = new GameObject("Check actor");
            actor.layer = 6;
            Rigidbody actorBody = actor.AddComponent<Rigidbody>();
            actorBody.isKinematic = true;
            actorBody.useGravity = false;
            actorBody.position = new Vector3(10f, 1f, 0f);
            SphereCollider firstCollider = actor.AddComponent<SphereCollider>();
            firstCollider.radius = 0.25f;
            SphereCollider secondCollider = actor.AddComponent<SphereCollider>();
            secondCollider.radius = 0.25f;
            secondCollider.center = Vector3.right * 0.5f;
            yield return 0.1f;

            actorBody.position = Vector3.up;
            yield return 0.15f;
            Check(plate.IsOccupied && plate.IsActive && door.WantsOpen && !crusher.IsReady,
                "Entering activates both effects through physics callbacks.");
            Check(!independentPlate.IsActive, "Plates sharing settings keep independent runtime state.");

            yield return 3.5f;
            Check(plate.IsActive && door.IsOpen && crusher.IsReady,
                "Holding the plate keeps the door open and lets the crusher finish its cycle.");
            yield return 0.4f;
            Check(crusher.IsReady, "A held activation does not repeatedly restart the crusher.");

            actorBody.position = new Vector3(10f, 1f, 0f);
            yield return 0.15f;
            Check(!plate.IsOccupied && plate.IsActive && plate.RemainingReleaseDelay > 0f,
                "Leaving starts the release countdown without closing the door.");
            yield return 0.35f;
            Check(plate.IsActive && door.WantsOpen, "Effects remain active during the one-second grace period.");

            actorBody.position = Vector3.up;
            yield return 0.15f;
            Check(plate.IsOccupied && plate.IsActive && crusher.IsReady,
                "Reentering during grace cancels release without sending another activation.");
            yield return 1.1f;
            Check(plate.IsActive && door.WantsOpen, "The cancelled deadline does not release the occupied plate.");

            firstCollider.enabled = false;
            yield return 0.15f;
            Check(plate.IsOccupied && plate.IsActive, "One remaining actor collider keeps the plate occupied.");
            secondCollider.enabled = false;
            yield return 0.15f;
            Check(!plate.IsOccupied && plate.IsActive, "Removing the last collider starts delayed release.");
            yield return 1.15f;
            Check(!plate.IsActive && !door.WantsOpen, "The empty plate releases after one second.");
            yield return 0.2f;
            Check((doorBody.position - closedPosition).sqrMagnitude < 0.0001f,
                "The door returns to its closed position through Rigidbody motion.");

            firstCollider.enabled = true;
            secondCollider.enabled = true;
            yield return 0.15f;
            Check(plate.IsActive && !crusher.IsReady, "A fresh activation starts a new crusher cycle.");
            actor.SetActive(false);
            yield return 0.15f;
            Check(!plate.IsOccupied && plate.IsActive, "Disabling an occupant is cleaned up and begins grace.");
            yield return 1.15f;
            Check(!plate.IsActive && !crusher.IsReady,
                "Release closes the door while the crusher continues its existing cycle.");
            yield return 2.5f;
            Check(crusher.IsReady, "The crusher completes retraction and rearms after release.");

            actor.SetActive(true);
            yield return 0.15f;
            plate.enabled = false;
            yield return 0.15f;
            Check(!plate.IsActive && !door.WantsOpen, "Disabling a plate releases its effects immediately.");
            plate.enabled = true;
            yield return 0.15f;
            Check(plate.IsOccupied && plate.IsActive,
                "Reenabling a plate recognizes an actor already overlapping it.");
        }

        private static T CreateEffect<T>(string name, Vector3 position, ScriptableObject settings) where T : TriggerEffect
        {
            GameObject fixture = new GameObject(name);
            fixture.SetActive(false);
            fixture.transform.position = position;
            fixture.AddComponent<BoxCollider>();
            Rigidbody body = fixture.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            T effect = fixture.AddComponent<T>();
            SerializedObject serialized = new SerializedObject(effect);
            serialized.FindProperty("settings").objectReferenceValue = settings;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            fixture.SetActive(true);
            return effect;
        }

        private static PressurePlateTrigger CreatePlate(string name, Vector3 position,
            PressurePlateSettings settings, params TriggerEffect[] effects)
        {
            GameObject fixture = new GameObject(name);
            fixture.SetActive(false);
            fixture.transform.position = position;
            BoxCollider collider = fixture.AddComponent<BoxCollider>();
            collider.size = new Vector3(4f, 2f, 4f);
            collider.center = Vector3.up;
            collider.isTrigger = true;
            PressurePlateTrigger plate = fixture.AddComponent<PressurePlateTrigger>();
            SerializedObject serialized = new SerializedObject(plate);
            serialized.FindProperty("settings").objectReferenceValue = settings;
            serialized.FindProperty("actorLayers").intValue = 1 << 6;
            SerializedProperty targets = serialized.FindProperty("effects");
            targets.arraySize = effects.Length;
            for (int i = 0; i < effects.Length; i++)
                targets.GetArrayElementAtIndex(i).objectReferenceValue = effects[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            fixture.SetActive(true);
            return plate;
        }

        private static void SetFloat(UnityEngine.Object target, string name, float value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(name).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("FAIL: " + message);
            results.Add("PASS: " + message);
        }

        private static void Complete(bool passed, string message)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= ObserveLog;
            results.Add(message);
            File.WriteAllLines("Library/PuzzlePrototypeChecks.txt", results);
            SessionState.SetBool(Prefix + "Requested", false);
            SessionState.SetBool(Prefix + "Complete", true);
            SessionState.SetInt(Prefix + "ExitCode", passed ? 0 : 1);
            if (passed) Debug.Log(message);
            else Debug.LogError(message);
            EditorApplication.ExitPlaymode();
        }

        private static void FinishInEditor()
        {
            if (!SessionState.GetBool(Prefix + "Complete", false))
                return;
            SessionState.SetBool(Prefix + "Complete", false);
            int exitCode = SessionState.GetInt(Prefix + "ExitCode", 1);
            if (SessionState.GetBool(Prefix + "Batch", false))
            {
                EditorApplication.Exit(exitCode);
                return;
            }

            SavedScenes saved = JsonUtility.FromJson<SavedScenes>(SessionState.GetString(Prefix + "Scenes", "{}"));
            if (saved.paths != null && saved.paths.Length > 0)
            {
                SceneSetup[] sceneSetup = new SceneSetup[saved.paths.Length];
                for (int i = 0; i < sceneSetup.Length; i++)
                    sceneSetup[i] = new SceneSetup
                    {
                        path = saved.paths[i],
                        isLoaded = saved.loaded[i],
                        isActive = saved.activeIndex == i
                    };
                EditorSceneManager.RestoreSceneManagerSetup(sceneSetup);
            }
            EditorUtility.DisplayDialog("Trigger and effect checks",
                (exitCode == 0 ? "All checks passed." : "A check failed.")
                + "\nReport: Library/PuzzlePrototypeChecks.txt", "OK");
        }
    }
}
