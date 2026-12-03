using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A level object with state beyond "still here / active" (e.g. an altar that has manifested).
/// Objects that exist when the level is built are matched up again on load by their type and
/// starting position, so this is all they need.
/// </summary>
public interface ISaveState
{
    string CaptureState();
    void RestoreState(string state);
}

/// <summary>Everything in one save file (JSON via JsonUtility: plain serializable fields only).</summary>
[Serializable]
public class SaveData
{
    public int version = 1;
    public string scenePath, sceneName, title, savedAt;
    public float playSeconds;

    public TerrainState terrain;
    public List<ResCount> inventory = new List<ResCount>();
    public int wonder;

    public List<GlimmerState> party = new List<GlimmerState>();
    public int activeIndex;
    public Vector3 playerPos;
    public float playerYaw;

    public bool hasClock;
    public int day;
    public float timeOfDay;

    public List<KeyedState> keyed = new List<KeyedState>();
    public List<StationState> stations = new List<StationState>();
    public List<PlotState> plots = new List<PlotState>();
    public List<Vector3> dens = new List<Vector3>();
    public List<PieceState> pieces = new List<PieceState>();
    public List<FoundationState> foundations = new List<FoundationState>();

    public bool hasEnergy;               // saves from before tiredness don't have it
    public float playerEnergy;
    public bool wellRested;
    public int nightsInBag, nightsOnCot, nightsInBed;
    public List<WorkerState> workers = new List<WorkerState>();

    public List<QuestState> quests = new List<QuestState>();
    public string trackedQuest;
    public bool hasWaypoint;
    public Vector3 waypoint;

    public List<string> codexUnlocked = new List<string>();
    public List<string> codexSeen = new List<string>();
    public int[] factoryStats;
}

[Serializable]
public class TerrainState
{
    public int width, depth;
    public int[] height, water, region, claim, revealed;
    public bool smooth;
}

[Serializable] public class ResCount { public string id; public int count; }

[Serializable]
public class GlimmerState
{
    public string name;
    public int level, xp, selectedTool;
    public float bond;
    public float energy = 1f;
}

/// <summary>A level object that existed when the level was built.</summary>
[Serializable]
public class KeyedState
{
    public string key;
    public bool present, active;
    public string state;
}

[Serializable]
public class StationState
{
    public string type;
    public Vector3 pos;
    public int stone, warmstone;          // old saves (before workshops): a smelter's contents
    public string recipe;                 // Workshop: which recipe; WateringPost: which water kind
    public List<ResCount> inputs = new List<ResCount>();
    public List<ResCount> outputs = new List<ResCount>();
}

[Serializable]
public class FoundationState
{
    public Vector3 pos;
    public int floor;
}

[Serializable]
public class PieceState
{
    public int kind;                      // PieceKind
    public Vector3 pos;
    public int uses;
}

[Serializable]
public class PlotState
{
    public Vector3 pos;
    public bool planted, ripe, wilted, handTended;
    public float growth, waterLeft, dryDays;
    public int crop;                      // FarmPlot.CropKind
}

[Serializable]
public class WorkerState
{
    public string name, kind;
    public int element, trait, speed, wisdom;
    public Color color;
    public float energy;
    public bool fed;
    public int level;
    public float xp;
    public Vector3 pos;
    public bool hasJob;
    public string jobType;
    public Vector3 jobPos;
}

[Serializable]
public class QuestState
{
    public string id;
    public int current;
}

/// <summary>What the Saves page shows for a slot (read from the file header fields).</summary>
public class SlotInfo
{
    public string slot;
    public bool exists;
    public string title, sceneName, savedAt;
    public float playSeconds;
    public Texture2D thumbnail;
}
