using System;
using UnityEngine;

namespace SilenceGun.Core
{
    [Serializable]
    public class IntelHotspotData
    {
        public string id;
        public string title;
        public string pinCategory = "Target"; // Target, Alarm, Sabotage
        [TextArea(2, 4)]
        public string storyNote;
        public Vector2 mapNormalizedPos = new Vector2(0.5f, 0.5f);
        public string cameraAnchorName;
        public Color pinColor = new Color(0.92f, 0.25f, 0.22f);
        public Sprite reconPhoto;
    }

    [Serializable]
    public class InsertionPointData
    {
        public string id;
        public string label;
        [TextArea(1, 3)]
        public string tacticalNote;
        public Vector2 mapNormalizedPos = new Vector2(0.2f, 0.2f);
        public string spawnAnchorName;
    }

    [CreateAssetMenu(menuName = "SILENCE GUN/Mission Briefing", fileName = "MissionBriefing")]
    public class MissionBriefingSO : ScriptableObject
    {
        public string missionCodeName = "작전명: 사일런트 던";
        public string eraDateLocation = "1944.06.03 · 노르망디 후방 철도 보급 기지";
        [TextArea(4, 8)]
        public string commanderBriefingText;
        public IntelHotspotData[] hotspots;
        public InsertionPointData[] insertionPoints;
    }
}
