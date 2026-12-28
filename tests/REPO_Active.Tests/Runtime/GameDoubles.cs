extern alias EngineForBepInEx;
global using KeyCode = EngineForBepInEx::UnityEngine.KeyCode;

using System;
using System.Collections.Generic;
using UnityEngine;

// 只模拟本插件读取的游戏接口。OnClick 不自动确认，测试显式驱动网络确认与结算。
internal sealed class ExtractionPoint : UnityEngine.Object
{
    internal enum State { None, Idle, Active, Success, Warning, Cancel, Extracting, Complete, Surplus, TaxReturn }

    public State currentState = State.Idle;
    public State stateSetTo = State.None;
    public bool settingState;
    public bool isLocked;
    public bool isActiveAndEnabled = true;
    public readonly Transform transform = new Transform();
    public int Clicks { get; private set; }
    public void OnClick() => Clicks++;
}

internal sealed class RoundDirector : UnityEngine.Object
{
    public static RoundDirector instance = null!;
    public readonly List<GameObject> extractionPointList = new List<GameObject>();
    public bool extractionPointActive;
    public bool allExtractionPointsCompleted;
    public bool extractionPointsFetched = true;
    public int extractionPoints = 3;
    public int haulGoal = 30000;
    public int extractionPointsCompleted;
    public readonly List<PhysGrabObject> physGrabObjects = new List<PhysGrabObject>();
}

internal sealed class Level : UnityEngine.Object { }

internal sealed class LevelGenerator : UnityEngine.Object
{
    public static LevelGenerator Instance = null!;
    public readonly Level Level = new Level();
    public bool Generated = true;
    public LevelPoint LevelPathTruck = null!;
}

internal sealed class LevelPoint : UnityEngine.Object
{
    public readonly Transform transform = new Transform();
}

internal sealed class PlayerAvatar : UnityEngine.Object
{
    public PlayerDeathHead playerDeathHead = null!;
    public static PlayerAvatar instance = null!;
    public readonly Transform transform = new Transform();
    public bool isDisabled;
    public bool spawned = true;
    public Vector3 spawnPosition;
}

internal sealed class GameDirector : UnityEngine.Object
{
    public enum gameState { Load, Start, Main, Outro, Result, End, EndWait, Death }
    public static GameDirector instance = null!;
    public gameState currentState = gameState.Main;
    public readonly List<PlayerAvatar> PlayerList = new List<PlayerAvatar>();
}

internal sealed class RunManager : UnityEngine.Object
{
    public static RunManager instance = null!;
}

internal sealed class MenuPage : UnityEngine.Object
{
    internal enum PageState { Opening, Active, Closing, Inactive, Activating, Closed }
    public PageState currentPageState = PageState.Active;
    public bool isActiveAndEnabled = true;
}

internal enum InputKey { Chat, Menu }

internal sealed class InputManager : UnityEngine.Object
{
    public static InputManager instance = new InputManager();
    public InputKey? Pressed;
}

internal sealed class MenuManager : UnityEngine.Object
{
    public static MenuManager instance = null!;
    public readonly List<MenuPage> allPages = new List<MenuPage>();
}

internal static class SemiFunc
{
    internal static bool Host;
    internal static bool InLevel;
    internal static bool InChat;
    public static bool IsMasterClientOrSingleplayer() => Host;
    public static bool RunIsLevel(Level level) => InLevel;
    public static bool NoTextInputsActive() => !InChat;
    public static bool InputDown(InputKey key) => InputManager.instance.Pressed == key;
}

namespace UnityEngine
{
    internal static class Input
    {
        internal static KeyCode Down;
        internal static bool GetKeyDown(KeyCode key) => Down == key;
    }

    internal class Object
    {
        private static int _next;
        private readonly int _id = ++_next;
        public virtual int GetInstanceID() => _id;
        public bool Destroyed;
        public static implicit operator bool(Object? value) => value != null && !value.Destroyed;
    }

    internal sealed class Transform
    {
        public Vector3 position;
    }

    internal sealed class GameObject : Object
    {
        public readonly int Id;
        public ExtractionPoint Point;
        public bool activeInHierarchy = true;

        public GameObject(int id, ExtractionPoint point)
        {
            Id = id;
            Point = point;
        }

        public bool TryGetComponent(out ExtractionPoint point)
        {
            point = Point;
            return point;
        }

        public override int GetInstanceID() => Id;
    }

    internal readonly struct Vector3 : IEquatable<Vector3>
    {
        internal readonly float X;
        internal readonly float Y;
        internal readonly float Z;

        public Vector3(float x, float y = 0, float z = 0)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float sqrMagnitude => X * X + Y * Y + Z * Z;
        public static float Distance(Vector3 a, Vector3 b) => (float)Math.Sqrt((a - b).sqrMagnitude);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public bool Equals(Vector3 other) => X == other.X && Y == other.Y && Z == other.Z;
        public override bool Equals(object? obj) => obj is Vector3 v && Equals(v);
        public override int GetHashCode() => (X, Y, Z).GetHashCode();
    }

    internal static class Time
    {
        public static float timeScale;
    }
}

namespace UnityEngine.AI
{
    internal enum NavMeshPathStatus { PathComplete, PathPartial, PathInvalid }

    internal sealed class NavMeshPath
    {
        public Vector3[] corners = Array.Empty<Vector3>();
        public NavMeshPathStatus status;

        public int GetCornersNonAlloc(Vector3[] buffer)
        {
            int count = Math.Min(buffer.Length, corners.Length);
            Array.Copy(corners, buffer, count);
            return count;
        }
    }

    internal struct NavMeshHit
    {
        public Vector3 position;
    }

    internal static class NavMesh
    {
        public const int AllAreas = -1;
        public static int Calls;
        public static float RequiredRadius;
        public static NavMeshPathStatus Status;
        public static Func<Vector3, Vector3, Vector3[]> Path = null!;

        public static void Reset()
        {
            Calls = 0;
            RequiredRadius = 0;
            Status = NavMeshPathStatus.PathComplete;
            Path = (a, b) => new[] { a, b };
        }

        public static bool SamplePosition(Vector3 position, out NavMeshHit hit, float radius, int areas)
        {
            hit = new NavMeshHit { position = position };
            return radius >= RequiredRadius;
        }

        public static bool CalculatePath(Vector3 start, Vector3 end, int areas, NavMeshPath path)
        {
            Calls++;
            path.status = Status;
            path.corners = Path(start, end);
            return Status != NavMeshPathStatus.PathInvalid;
        }
    }
}
