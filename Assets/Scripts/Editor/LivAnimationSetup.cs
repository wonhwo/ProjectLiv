#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class LivAnimationSetup
{
    private const string Root = "Assets/Art/Characters/Liv";
    private const string AnimDir = Root + "/Animations";
    private const string ControllerPath = Root + "/Animator/Liv.controller";
    private const string ControllerGuid = "03a01f7e705b8264ea270c2757b6efc2";
    private const float FrameRate = 12f;

    [MenuItem("Tools/Liv/Rebuild Animations")]
    public static void RebuildAnimations()
    {
        BuildPhaseAClips();
        RebuildAnimator();
        WireSceneReferences();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Liv] Phase A animations rebuilt and scene wired.");
    }

    /// <summary>
    /// Rebuild deletes/recreates Liv.controller; scene GUID refs can break until reassigned.
    /// </summary>
    public static void WireSceneReferences()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError("[Liv] Animator controller missing at " + ControllerPath);
            return;
        }

        var liv = GameObject.Find("Liv");
        if (liv == null)
        {
            Debug.LogWarning("[Liv] No Liv in open scene — skipped animator wiring.");
            return;
        }

        var anim = liv.GetComponentInChildren<Animator>();
        if (anim == null)
        {
            Debug.LogWarning("[Liv] No Animator on Liv — skipped animator wiring.");
            return;
        }

        anim.runtimeAnimatorController = controller;
        EditorUtility.SetDirty(anim);

        var spriteRenderer = anim.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = liv.GetComponentInChildren<SpriteRenderer>();
        }

        var player = liv.GetComponent<LivController2D>();
        if (player != null)
        {
            var so = new SerializedObject(player);
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("spriteRenderer").objectReferenceValue = spriteRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(player);
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    private static void BuildPhaseAClips()
    {
        BuildClip(AnimDir + "/Liv_Idle.anim", Sprites("Idle", "Idle", 6), FrameRate, true);

        BuildClip(AnimDir + "/Liv_Walk_Start.anim", Sprites("Walk/ToWalk", "ToWalk", 3), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Walk_Loop.anim", Sprites("Walk/Walking", "Walking", 18), FrameRate, true);
        BuildClip(AnimDir + "/Liv_Walk_Stop.anim", Sprites("Walk/BreakWalk", "BreakWalk", 3), FrameRate, false);

        BuildClip(AnimDir + "/Liv_Run_Start.anim", CombineSprites(
            Sprites("Run/ToRun", "ToRun", 3),
            Sprites("Run/Running", "Running", 3)), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Run_Loop.anim", Sprites("Run/Running", "Running", 8), FrameRate, true);
        BuildClip(AnimDir + "/Liv_Run_Stop.anim", Sprites("Run/BreakRun", "BreakRun", 7), FrameRate, false);

        BuildClip(AnimDir + "/Liv_Sprint_Start.anim", Sprites("Run/Sprint/ToSprint", "ToSprint", 6), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Sprint_Loop.anim", Sprites("Run/Sprint/Loop/NoFX", "Sprinting", 8), FrameRate, true);
        BuildClip(AnimDir + "/Liv_Sprint_Stop.anim", Sprites("Run/Sprint/Loop/Break", "Break", 5), FrameRate, false);

        BuildClip(AnimDir + "/Liv_Jump.anim", Sprites("JumpAndFall/Jump", "Jump", 2), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Jump_Diagonal.anim", Sprites("JumpAndFall/Jumping_", "Jumping(2)", 3), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Air_Turn.anim", Sprites("JumpAndFall/Jumping", "Jumping", 3), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Fall.anim", Sprites("JumpAndFall/Fall", "Fall", 3), FrameRate, true);
        BuildClip(AnimDir + "/Liv_Land.anim", Sprites("JumpAndFall/Land/NoFX", "Land", 5), FrameRate, false);
        BuildClip(AnimDir + "/Liv_LandHard.anim", LandHardSprites(11), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Land_Roll_Sprint.anim", CombineSprites(
            Sprites("JumpAndFall/Land/NoFX", "Land", 1),
            Sprites("Run/Sprint/Loop/NoFX", "Sprinting", 3)), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Land_Roll_Run.anim", CombineSprites(
            Sprites("JumpAndFall/Land/NoFX", "Land", 2),
            Sprites("Run/Running", "Running", 2)), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Land_Roll_Walk.anim", CombineSprites(
            Sprites("JumpAndFall/Land/NoFX", "Land", 2),
            Sprites("Walk/Walking", "Walking", 2)), FrameRate, false);

        BuildClip(AnimDir + "/Liv_Run_TurnLeft.anim", Sprites("Run/RunRight/TurnLeft/1", "TurnLeft", 4), FrameRate, false);
        BuildClip(AnimDir + "/Liv_Run_TurnRight.anim", Sprites("Run/RunLeft/TurnRight", "TurnRight", 6), FrameRate, false);
        BuildClip(AnimDir + "/Liv_TrickTurn.anim", Sprites("Run/TrickTurn", "TrickTurn", 6), FrameRate, false);

        BuildClip(AnimDir + "/Liv_ImpulseJump.anim", ImpulseJumpSprites(9), FrameRate, false);
        BuildClip(AnimDir + "/Liv_SFalling.anim", Sprites("SprintJump/SFalling", "SFalling", 3), FrameRate, true);
        BuildClip(AnimDir + "/Liv_SLand.anim", Sprites("SprintJump/SLand", "SLand", 13), FrameRate, false);
    }

    private static string[] Sprites(string folder, string prefix, int count)
    {
        var paths = new string[count];
        for (var i = 0; i < count; i++)
        {
            paths[i] = $"{Root}/Sprites/{folder}/{prefix}{i + 1}.png";
        }

        return paths;
    }

    private static string[] ImpulseJumpSprites(int count)
    {
        var paths = new string[count];
        for (var i = 0; i < count; i++)
        {
            paths[i] = $"{Root}/Sprites/SprintJump/InpulseJump/ImpulseJumpI{i + 1}.png";
        }

        return paths;
    }

    private static string[] LandHardSprites(int count)
    {
        var paths = new string[count];
        for (var i = 0; i < count; i++)
        {
            paths[i] = $"{Root}/Sprites/JumpAndFall/LandHard/NoFX/LandHard(NoFX){i + 1}.png";
        }

        return paths;
    }

    private static string[] CombineSprites(params string[][] groups)
    {
        var paths = new List<string>();
        foreach (var group in groups)
        {
            paths.AddRange(group);
        }

        return paths.ToArray();
    }

    private static void RebuildAnimator()
    {
        var controller = CreateFreshController();

        EnsureParameter(controller, "Speed", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "WantsMove", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "HasMoveInput", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "IsTurning", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "IsSprinting", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "IsWalking", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "IsAirborne", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "YVelocity", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "Jump", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "ImpulseJump", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "IsImpulseJump", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "IsDiagonalJump", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "TurnLeft", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "TurnRight", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "HardLand", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "QuickLand", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "SLandRecover", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "AirTurn", AnimatorControllerParameterType.Trigger);

        var sm = controller.layers[0].stateMachine;

        var idle = AddState(sm, "Idle", LoadClip("Liv_Idle.anim"), new Vector3(300, 0, 0), true);
        var walkStart = AddState(sm, "Walk_Start", LoadClip("Liv_Walk_Start.anim"), new Vector3(100, 200, 0));
        var walkLoop = AddState(sm, "Walk_Loop", LoadClip("Liv_Walk_Loop.anim"), new Vector3(300, 200, 0));
        var walkStop = AddState(sm, "Walk_Stop", LoadClip("Liv_Walk_Stop.anim"), new Vector3(500, 200, 0));

        var runStart = AddState(sm, "Run_Start", LoadClip("Liv_Run_Start.anim"), new Vector3(100, 0, 0));
        var runLoop = AddState(sm, "Run_Loop", LoadClip("Liv_Run_Loop.anim"), new Vector3(500, 0, 0));
        var runStop = AddState(sm, "Run_Stop", LoadClip("Liv_Run_Stop.anim"), new Vector3(700, 0, 0));
        var runTurnLeft = AddState(sm, "Run_TurnLeft", LoadClip("Liv_Run_TurnLeft.anim"), new Vector3(500, -80, 0));
        var runTurnRight = AddState(sm, "Run_TurnRight", LoadClip("Liv_Run_TurnRight.anim"), new Vector3(500, -160, 0));
        // Short pivot turns (~0.19s left / ~0.25s right at 12fps).
        runTurnLeft.speed = 1.75f;
        runTurnRight.speed = 2.0f;

        var sprintStart = AddState(sm, "Sprint_Start", LoadClip("Liv_Sprint_Start.anim"), new Vector3(100, -120, 0));
        var sprintLoop = AddState(sm, "Sprint_Loop", LoadClip("Liv_Sprint_Loop.anim"), new Vector3(500, -120, 0));
        var sprintStop = AddState(sm, "Sprint_Stop", LoadClip("Liv_Sprint_Stop.anim"), new Vector3(700, -120, 0));
        var sprintTurnLeft = AddState(sm, "Sprint_TurnLeft", LoadClip("Liv_TrickTurn.anim"), new Vector3(500, -200, 0));
        var sprintTurnRight = AddState(sm, "Sprint_TurnRight", LoadClip("Liv_TrickTurn.anim"), new Vector3(500, -240, 0));
        sprintTurnLeft.speed = 1.65f;
        sprintTurnRight.speed = 1.65f;

        var jump = AddState(sm, "Jump", LoadClip("Liv_Jump.anim"), new Vector3(300, -260, 0));
        var jumpDiagonal = AddState(sm, "Jump_Diagonal", LoadClip("Liv_Jump_Diagonal.anim"), new Vector3(300, -320, 0));
        var airTurn = AddState(sm, "Air_Turn", LoadClip("Liv_Air_Turn.anim"), new Vector3(400, -320, 0));
        var fall = AddState(sm, "Fall", LoadClip("Liv_Fall.anim"), new Vector3(500, -260, 0));
        var land = AddState(sm, "Land", LoadClip("Liv_Land.anim"), new Vector3(500, -320, 0));
        var landHard = AddState(sm, "Land_Hard", LoadClip("Liv_LandHard.anim"), new Vector3(500, -400, 0));
        var landRollSprint = AddState(sm, "Land_Roll_Sprint", LoadClip("Liv_Land_Roll_Sprint.anim"), new Vector3(650, -280, 0));
        landRollSprint.speed = 1.35f;
        var landRollRun = AddState(sm, "Land_Roll_Run", LoadClip("Liv_Land_Roll_Run.anim"), new Vector3(650, -320, 0));
        var landRollWalk = AddState(sm, "Land_Roll_Walk", LoadClip("Liv_Land_Roll_Walk.anim"), new Vector3(650, -360, 0));

        var impulseJump = AddState(sm, "ImpulseJump", LoadClip("Liv_ImpulseJump.anim"), new Vector3(100, -480, 0));
        impulseJump.speed = 1.15f;
        var sFalling = AddState(sm, "SFalling", LoadClip("Liv_SFalling.anim"), new Vector3(300, -480, 0));
        var sLand = AddState(sm, "SLand", LoadClip("Liv_SLand.anim"), new Vector3(500, -480, 0));
        sLand.speed = 1.35f;

        // Idle -> locomotion starts
        T(idle, walkStart, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "IsWalking"), C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "IsSprinting"));
        T(idle, runStart, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.IfNot, "IsWalking"), C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "IsSprinting"));
        T(idle, sprintStart, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "HasMoveInput"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "SLandRecover"));
        // Idle -> turn (lets idle pivot before moving)
        T(idle, runTurnLeft, 0.05f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "IsWalking"), C(CondMode.If, "TurnLeft"));
        T(idle, runTurnRight, 0.05f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "IsWalking"), C(CondMode.If, "TurnRight"));

        // Walk chain — turn before stop; stop uses WantsMove (grace) to avoid key-gap drops while walking
        T(walkStart, runTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(walkStart, runTurnRight, 0.05f, C(CondMode.If, "TurnRight"));
        T(walkStart, walkStop, 0f, C(CondMode.IfNot, "IsTurning"), C(CondMode.IfNot, "WantsMove"));
        TExit(walkStart, walkLoop, 0.9f);
        T(walkLoop, runTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(walkLoop, runTurnRight, 0.05f, C(CondMode.If, "TurnRight"));
        T(walkLoop, walkStop, 0f, C(CondMode.IfNot, "IsTurning"), C(CondMode.IfNot, "WantsMove"));
        T(walkLoop, runStart, 0f, C(CondMode.IfNot, "IsWalking"), C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "IsSprinting"));
        T(walkLoop, sprintStart, 0f, C(CondMode.If, "HasMoveInput"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "SLandRecover"));
        T(walkStop, runTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"), C(CondMode.If, "HasMoveInput"));
        T(walkStop, runTurnRight, 0.05f, C(CondMode.If, "TurnRight"), C(CondMode.If, "HasMoveInput"));
        T(walkStop, walkStart, 0f, C(CondMode.If, "HasMoveInput"), C(CondMode.If, "IsWalking"));
        TFullExit(walkStop, idle);

        // Run chain (default locomotion) — turn transitions before stop
        TFullExit(runStart, runLoop);
        T(runStart, runStop, 0f, C(CondMode.IfNot, "IsTurning"), C(CondMode.IfNot, "WantsMove"));
        T(runStart, runTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(runStart, runTurnRight, 0.05f, C(CondMode.If, "TurnRight"));
        T(runLoop, runTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(runLoop, runTurnRight, 0.05f, C(CondMode.If, "TurnRight"));
        T(runLoop, runStop, 0f, C(CondMode.IfNot, "IsTurning"), C(CondMode.IfNot, "WantsMove"));
        T(runLoop, walkStart, 0f, C(CondMode.If, "IsWalking"), C(CondMode.If, "WantsMove"));
        T(runLoop, sprintStart, 0f, C(CondMode.If, "HasMoveInput"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "SLandRecover"));
        T(runStop, runStart, 0f, C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsSprinting"));
        TFullExit(runStop, idle);

        // Sprint chain — TrickTurn pivot; stop uses WantsMove (grace) like walk/run
        T(sprintStart, sprintTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(sprintStart, sprintTurnRight, 0.05f, C(CondMode.If, "TurnRight"));
        T(sprintStart, sprintStop, 0f, C(CondMode.IfNot, "IsTurning"), C(CondMode.IfNot, "WantsMove"), C(CondMode.IfNot, "IsImpulseJump"), C(CondMode.IfNot, "QuickLand"));
        TExit(sprintStart, sprintLoop, 0.9f, C(CondMode.IfNot, "SLandRecover"));
        T(sprintLoop, sprintTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(sprintLoop, sprintTurnRight, 0.05f, C(CondMode.If, "TurnRight"));
        T(sprintLoop, sprintStop, 0f, C(CondMode.IfNot, "IsTurning"), C(CondMode.IfNot, "WantsMove"), C(CondMode.IfNot, "IsImpulseJump"), C(CondMode.IfNot, "QuickLand"));
        T(sprintLoop, runStart, 0f, C(CondMode.IfNot, "IsSprinting"), C(CondMode.If, "HasMoveInput"));
        T(sprintLoop, walkLoop, 0f, C(CondMode.If, "IsWalking"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.If, "HasMoveInput"));
        T(sprintStop, sprintTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"), C(CondMode.If, "HasMoveInput"));
        T(sprintStop, sprintTurnRight, 0.05f, C(CondMode.If, "TurnRight"), C(CondMode.If, "HasMoveInput"));
        T(sprintStop, runStart, 0f, C(CondMode.If, "HasMoveInput"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.IfNot, "IsWalking"));
        TFullExit(sprintStop, idle);

        // Sprint trick turn exits
        TExitBlend(sprintTurnLeft, sprintLoop, 0.82f, 0.06f, C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));
        TExitBlend(sprintTurnLeft, sprintStop, 0.82f, 0.06f, C(CondMode.IfNot, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));
        TExitBlend(sprintTurnRight, sprintLoop, 0.82f, 0.06f, C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));
        TExitBlend(sprintTurnRight, sprintStop, 0.82f, 0.06f, C(CondMode.IfNot, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));

        // Run turn — stop when intent ends; sprint loop while WantsMove (grace-safe)
        TExitBlend(runTurnLeft, walkStop, 0.88f, 0.05f, C(CondMode.If, "IsWalking"), C(CondMode.IfNot, "WantsMove"));
        TExitBlend(runTurnLeft, sprintLoop, 0.85f, 0.05f, C(CondMode.If, "IsSprinting"), C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));
        TExitBlend(runTurnLeft, sprintStop, 0.85f, 0.05f, C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));
        TExitBlend(runTurnLeft, runStop, 0.85f, 0.05f, C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.IfNot, "WantsMove"));
        TExitBlend(runTurnLeft, walkLoop, 0.88f, 0.05f, C(CondMode.If, "IsWalking"), C(CondMode.If, "HasMoveInput"));
        TExitBlend(runTurnLeft, runLoop, 0.85f, 0.05f, C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.If, "HasMoveInput"));
        TExitBlend(runTurnRight, walkStop, 0.88f, 0.05f, C(CondMode.If, "IsWalking"), C(CondMode.IfNot, "WantsMove"));
        TExitBlend(runTurnRight, sprintLoop, 0.85f, 0.05f, C(CondMode.If, "IsSprinting"), C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));
        TExitBlend(runTurnRight, sprintStop, 0.85f, 0.05f, C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "WantsMove"), C(CondMode.IfNot, "SLandRecover"));
        TExitBlend(runTurnRight, runStop, 0.85f, 0.05f, C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.IfNot, "WantsMove"));
        TExitBlend(runTurnRight, walkLoop, 0.88f, 0.05f, C(CondMode.If, "IsWalking"), C(CondMode.If, "HasMoveInput"));
        TExitBlend(runTurnRight, runLoop, 0.85f, 0.05f, C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.If, "HasMoveInput"));

        // Airborne
        Any(sm, impulseJump, 0f, C(CondMode.If, "ImpulseJump"));
        Any(sm, jump, 0f, C(CondMode.If, "Jump"), C(CondMode.IfNot, "IsDiagonalJump"));
        Any(sm, jumpDiagonal, 0f, C(CondMode.If, "Jump"), C(CondMode.If, "IsDiagonalJump"));
        T(idle, fall, 0f, C(CondMode.If, "IsAirborne"));
        T(walkLoop, fall, 0f, C(CondMode.If, "IsAirborne"));
        T(walkStart, fall, 0f, C(CondMode.If, "IsAirborne"));
        T(runLoop, fall, 0f, C(CondMode.If, "IsAirborne"));
        T(runStart, fall, 0f, C(CondMode.If, "IsAirborne"));
        T(sprintLoop, fall, 0f, C(CondMode.If, "IsAirborne"));
        T(sprintStart, fall, 0f, C(CondMode.If, "IsAirborne"));
        T(jump, fall, 0f, C(CondMode.If, "IsAirborne"), C(CondMode.Less, "YVelocity", 0.05f));
        T(jumpDiagonal, fall, 0f, C(CondMode.If, "IsAirborne"), C(CondMode.Less, "YVelocity", 0.05f));
        T(jumpDiagonal, fall, 0.06f, C(CondMode.If, "IsAirborne"), C(CondMode.IfNot, "IsDiagonalJump"));
        // Air turn behaves like a soft airborne landing (small blend, no hard cut)
        T(jumpDiagonal, airTurn, 0.06f, C(CondMode.If, "AirTurn"));
        TExitBlend(airTurn, fall, 0.85f, 0.06f);

        // Sprint impulse jump — SFalling lands on SLand, then Sprint_Loop
        T(impulseJump, sFalling, 0f, C(CondMode.If, "IsAirborne"), C(CondMode.Less, "YVelocity", 0.05f));
        TExit(impulseJump, sFalling, 0.88f);
        T(sFalling, sLand, 0.08f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "HardLand"));
        T(sFalling, landHard, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "HardLand"));
        T(impulseJump, sLand, 0.05f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "HardLand"));

        T(sLand, sprintTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(sLand, sprintTurnRight, 0.05f, C(CondMode.If, "TurnRight"));

        // Landing — QuickLand: roll / !QuickLand+HardLand: Land_Hard / else: Land (light stop)
        const float hardLandToMoveBlend = 0.08f;

        T(jump, landRollSprint, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsImpulseJump"));
        T(jumpDiagonal, landRollSprint, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsImpulseJump"));
        T(fall, landRollSprint, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsImpulseJump"));

        T(jump, landRollRun, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.IfNot, "IsWalking"));
        T(jumpDiagonal, landRollRun, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.IfNot, "IsWalking"));
        T(fall, landRollRun, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.IfNot, "IsSprinting"), C(CondMode.IfNot, "IsWalking"));

        T(jump, landRollWalk, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsWalking"));
        T(jumpDiagonal, landRollWalk, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsWalking"));
        T(fall, landRollWalk, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.If, "QuickLand"), C(CondMode.If, "IsWalking"));

        T(landRollSprint, sprintTurnLeft, 0.05f, C(CondMode.If, "TurnLeft"));
        T(landRollSprint, sprintTurnRight, 0.05f, C(CondMode.If, "TurnRight"));

        T(jump, landHard, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.IfNot, "QuickLand"), C(CondMode.If, "HardLand"));
        T(jumpDiagonal, landHard, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.IfNot, "QuickLand"), C(CondMode.If, "HardLand"));
        T(fall, landHard, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.IfNot, "QuickLand"), C(CondMode.If, "HardLand"));

        T(jump, land, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.IfNot, "QuickLand"), C(CondMode.IfNot, "HardLand"));
        T(jumpDiagonal, land, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.IfNot, "QuickLand"), C(CondMode.IfNot, "HardLand"));
        T(fall, land, 0f, C(CondMode.IfNot, "IsAirborne"), C(CondMode.IfNot, "QuickLand"), C(CondMode.IfNot, "HardLand"));

        TExit(land, idle, 0.95f, C(CondMode.IfNot, "WantsMove"));
        TExitBlend(land, walkStart, 0.85f, hardLandToMoveBlend, C(CondMode.If, "WantsMove"), C(CondMode.If, "IsWalking"));
        TExitBlend(land, runStart, 0.85f, hardLandToMoveBlend, C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsSprinting"));
        TExitBlend(land, sprintStart, 0.85f, hardLandToMoveBlend, C(CondMode.If, "WantsMove"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "SLandRecover"));

        TExit(landHard, idle, 0.95f, C(CondMode.IfNot, "WantsMove"));
        TExitBlend(landHard, walkStart, 0.9f, hardLandToMoveBlend, C(CondMode.If, "WantsMove"), C(CondMode.If, "IsWalking"));
        TExitBlend(landHard, runStart, 0.9f, hardLandToMoveBlend, C(CondMode.If, "WantsMove"), C(CondMode.IfNot, "IsWalking"), C(CondMode.IfNot, "IsSprinting"));
        TExitBlend(landHard, sprintStart, 0.9f, hardLandToMoveBlend, C(CondMode.If, "WantsMove"), C(CondMode.If, "IsSprinting"), C(CondMode.IfNot, "SLandRecover"));

        EditorUtility.SetDirty(controller);
    }

    private static AnimationClip LoadClip(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimDir}/{fileName}");
    }

    private static AnimatorState AddState(
        AnimatorStateMachine sm,
        string name,
        Motion motion,
        Vector3 position,
        bool isDefault = false)
    {
        var state = sm.AddState(name, position);
        state.motion = motion;
        if (isDefault)
        {
            sm.defaultState = state;
        }

        return state;
    }

    private static AnimatorController CreateFreshController()
    {
        EnsureFolderExists(Root + "/Animator");

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AssetDatabase.SaveAssets();
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        RestoreControllerGuid();
        AssetDatabase.ImportAsset(ControllerPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) ?? controller;
    }

    private static void RestoreControllerGuid()
    {
        var metaPath = ControllerPath + ".meta";
        if (!File.Exists(metaPath))
        {
            return;
        }

        var meta = File.ReadAllText(metaPath);
        meta = Regex.Replace(meta, @"guid: [a-f0-9]+", "guid: " + ControllerGuid);
        File.WriteAllText(metaPath, meta);
    }

    private static void EnsureFolderExists(string assetFolderPath)
    {
        if (AssetDatabase.IsValidFolder(assetFolderPath))
        {
            return;
        }

        var parts = assetFolderPath.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private static void BuildClip(string clipPath, string[] spriteAssetPaths, float frameRate, bool loop)
    {
        var sprites = new List<Sprite>();
        foreach (var path in spriteAssetPaths)
        {
            var sprite = LoadSprite(path);
            if (sprite != null)
            {
                sprites.Add(sprite);
            }
        }

        if (sprites.Count == 0)
        {
            Debug.LogWarning("No sprites found for clip: " + clipPath);
            return;
        }

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.frameRate = frameRate;

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };

        var keys = new ObjectReferenceKeyframe[sprites.Count];
        for (var i = 0; i < sprites.Count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / frameRate,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    private static Sprite LoadSprite(string assetPath)
    {
        var fileName = Path.GetFileNameWithoutExtension(assetPath);
        Sprite first = null;

        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (asset is not Sprite sprite)
            {
                continue;
            }

            first ??= sprite;
            if (sprite.name.StartsWith(fileName))
            {
                return sprite;
            }
        }

        return first;
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (var parameter in controller.parameters)
        {
            if (parameter.name == name)
            {
                return;
            }
        }

        controller.AddParameter(name, type);
    }

    private enum CondMode
    {
        If,
        IfNot,
        Greater,
        Less,
        LessEqual
    }

    private static AnimatorConditionMode Map(CondMode mode)
    {
        return mode switch
        {
            CondMode.If => AnimatorConditionMode.If,
            CondMode.IfNot => AnimatorConditionMode.IfNot,
            CondMode.Greater => AnimatorConditionMode.Greater,
            CondMode.Less => AnimatorConditionMode.Less,
            CondMode.LessEqual => AnimatorConditionMode.Less,
            _ => AnimatorConditionMode.If
        };
    }

    private static (CondMode mode, string param, float threshold) C(CondMode mode, string param, float threshold = 0f)
    {
        return (mode, param, threshold);
    }

    private static void T(
        AnimatorState from,
        AnimatorState to,
        float exitTime,
        bool hasExitTime,
        params (CondMode mode, string param, float threshold)[] conditions)
    {
        if (from == null || to == null)
        {
            return;
        }

        var transition = from.AddTransition(to);
        transition.hasExitTime = hasExitTime;
        transition.exitTime = exitTime;
        transition.duration = 0f;
        transition.hasFixedDuration = true;

        if (conditions != null && conditions.Length > 0)
        {
            var list = new List<AnimatorCondition>(conditions.Length);
            foreach (var (mode, param, threshold) in conditions)
            {
                list.Add(new AnimatorCondition
                {
                    mode = Map(mode),
                    parameter = param,
                    threshold = threshold
                });
            }

            transition.conditions = list.ToArray();
        }
    }

    private static void T(
        AnimatorState from,
        AnimatorState to,
        float duration,
        params (CondMode mode, string param, float threshold)[] conditions)
    {
        T(from, to, 0f, false, conditions);
        from.transitions[from.transitions.Length - 1].duration = duration;
    }

    private static void TExit(AnimatorState from, AnimatorState to, float exitTime)
    {
        T(from, to, exitTime, true);
    }

    private static void TExit(
        AnimatorState from,
        AnimatorState to,
        float exitTime,
        params (CondMode mode, string param, float threshold)[] conditions)
    {
        T(from, to, exitTime, true, conditions);
    }

    private static void TExitBlend(
        AnimatorState from,
        AnimatorState to,
        float exitTime,
        float blendDuration,
        params (CondMode mode, string param, float threshold)[] conditions)
    {
        T(from, to, exitTime, true, conditions);
        from.transitions[from.transitions.Length - 1].duration = blendDuration;
    }

    private static void TFullExit(AnimatorState from, AnimatorState to)
    {
        T(from, to, 1f, true);
    }

    private static void Any(
        AnimatorStateMachine sm,
        AnimatorState to,
        float duration,
        params (CondMode mode, string param, float threshold)[] conditions)
    {
        if (to == null)
        {
            return;
        }

        var transition = sm.AddAnyStateTransition(to);
        transition.hasExitTime = false;
        transition.duration = duration;
        transition.hasFixedDuration = true;
        transition.canTransitionToSelf = false;

        if (conditions != null && conditions.Length > 0)
        {
            var list = new List<AnimatorCondition>(conditions.Length);
            foreach (var (mode, param, threshold) in conditions)
            {
                list.Add(new AnimatorCondition
                {
                    mode = Map(mode),
                    parameter = param,
                    threshold = threshold
                });
            }

            transition.conditions = list.ToArray();
        }
    }
}
#endif
