using System.Collections.Generic;
using UnityEngine;

namespace SanAndreasUnity.Accessibility
{
    /// <summary>
    /// The recorded lines the guide is allowed to say, and the street names that have one.
    /// Loaded once from Resources/Guide/lines.json, which is generated from the same list the
    /// clips were recorded from, so the ids here and the audio files can never drift apart.
    /// </summary>
    public class GuideBank
    {
        public class Line
        {
            public string id;
            public string text;
            public string cat;
            public string src;
        }

        static GuideBank _instance;
        public static GuideBank Instance { get { if (_instance == null) _instance = Load(); return _instance; } }

        readonly Dictionary<string, Line> _byId = new Dictionary<string, Line>();
        readonly Dictionary<string, string> _streetToId = new Dictionary<string, string>();

        public int Count { get { return _byId.Count; } }

        static GuideBank Load()
        {
            var bank = new GuideBank();
            var asset = Resources.Load<TextAsset>("Guide/lines");
            if (asset == null)
            {
                Debug.LogWarning("GuideBank: Resources/Guide/lines.json is missing; the guide will stay silent.");
                return bank;
            }
            var parsed = JsonUtility.FromJson<LinesFile>(asset.text);
            if (parsed == null || parsed.lines == null) return bank;
            foreach (var line in parsed.lines)
            {
                bank._byId[line.id] = line;
                if (!string.IsNullOrEmpty(line.src) && line.id.StartsWith("st_"))
                    bank._streetToId[line.src] = line.id;
            }
            return bank;
        }

        [System.Serializable]
        class LinesFile { public Line[] lines; }

        public bool Has(string id) { return _byId.ContainsKey(id); }

        public Line Get(string id)
        {
            Line line;
            return _byId.TryGetValue(id, out line) ? line : null;
        }

        /// <summary>The clip id for an OSM street name, or null when that street has no recording.</summary>
        public string StreetClip(string osmName)
        {
            if (string.IsNullOrEmpty(osmName)) return null;
            string id;
            return _streetToId.TryGetValue(osmName, out id) ? id : null;
        }

        /// <summary>The clip id for a place type, or null when that type has no recording.</summary>
        public string PlaceClip(string osmKind)
        {
            if (string.IsNullOrEmpty(osmKind)) return null;
            string id = "p_" + osmKind;
            return _byId.ContainsKey(id) ? id : null;
        }

        public string DistanceClip(float metres)
        {
            if (metres < 15f) return "m10";
            if (metres < 25f) return "m20";
            if (metres < 40f) return "m30";
            if (metres < 75f) return "m50";
            if (metres < 150f) return "m100";
            if (metres < 350f) return "m200";
            if (metres < 750f) return "m500";
            return "km1";
        }
    }
}
