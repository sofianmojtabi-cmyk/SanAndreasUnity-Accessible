using System.Collections.Generic;
using UnityEngine;

namespace SanAndreasUnity.Accessibility
{
    /// <summary>What the world can tell the reader. Anything it cannot answer stays unanswered.</summary>
    public interface IWorldFacts
    {
        Transform Player { get; }
        Transform Objective { get; }
        bool TryStreetName(Vector3 position, out string osmName);
        bool TryNearestPlaces(Vector3 position, float radius, int max, List<PlaceFact> results);
        bool IsBlockedAhead(Vector3 position, Vector3 direction, float metres);
    }

    public struct PlaceFact
    {
        public string osmKind;
        public Vector3 position;
    }

    /// <summary>
    /// Answers the four asks by composing recorded clips. It never invents a fact:
    /// when the world cannot tell it the street, the place or the way, it says so.
    /// </summary>
    public class LiveReader : MonoBehaviour
    {
        public static LiveReader Instance { get; private set; }

        /// <summary>Set by the game once the world can answer. Left null, every ask gets "I do not know".</summary>
        public IWorldFacts facts;

        [Tooltip("How far around him the reader will look for places.")]
        public float scanRadius = 120f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("LiveReader");
            DontDestroyOnLoad(go);
            go.AddComponent<LiveReader>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnEnable()
        {
            var input = AccessibleInput.Instance;
            if (input == null) return;
            input.AskWhereAmI += WhereAmI;
            input.AskWhoIsNear += WhatIsAround;
            input.AskWhatIsAround += WhatIsAround;
            input.AskDirections += Directions;
        }

        void OnDisable()
        {
            var input = AccessibleInput.Instance;
            if (input == null) return;
            input.AskWhereAmI -= WhereAmI;
            input.AskWhoIsNear -= WhatIsAround;
            input.AskWhatIsAround -= WhatIsAround;
            input.AskDirections -= Directions;
        }

        GuideVoice Voice { get { return GuideVoice.Instance; } }
        GuideBank Bank { get { return GuideBank.Instance; } }

        bool Ready
        {
            get { return Voice != null && facts != null && facts.Player != null; }
        }

        void Say(params string[] ids)
        {
            if (Voice == null) return;
            if (!Voice.Speak(ids)) Voice.Speak("nofact");
        }

        // ---- one tap: the street he is on, and how far the objective is
        public void WhereAmI()
        {
            if (!Ready) { Say("nofact"); return; }

            string osmName;
            string streetClip = null;
            if (facts.TryStreetName(facts.Player.position, out osmName))
                streetClip = Bank.StreetClip(osmName);

            var ids = new List<string>();
            if (streetClip != null) ids.Add(streetClip);
            else ids.Add("thisstreet");     // true even when the name is unknown: it is a street

            if (facts.Objective != null)
            {
                float d = Vector3.Distance(facts.Player.position, facts.Objective.position);
                ids.Add(Bank.DistanceClip(d));
            }
            Say(ids.ToArray());
        }

        // ---- two fingers: what is around him, up to two real places with distance and side
        public void WhatIsAround()
        {
            if (!Ready) { Say("nofact"); return; }

            var places = new List<PlaceFact>();
            if (!facts.TryNearestPlaces(facts.Player.position, scanRadius, 2, places) || places.Count == 0)
            {
                Say("nothing");
                return;
            }

            var ids = new List<string>();
            foreach (var place in places)
            {
                string clip = Bank.PlaceClip(place.osmKind);
                if (clip == null) continue;               // a type we have no word for is not described
                ids.Add(clip);
                float d = Vector3.Distance(facts.Player.position, place.position);
                ids.Add(Bank.DistanceClip(d));
                ids.Add(Side(place.position));
            }
            if (ids.Count == 0) { Say("nofact"); return; }
            Say(ids.ToArray());
        }

        // ---- three fingers: the turn, the street to take, the distance
        public void Directions()
        {
            if (!Ready || facts.Objective == null) { Say("nofact"); return; }

            Vector3 to = facts.Objective.position - facts.Player.position;
            float signed = Vector3.SignedAngle(facts.Player.forward, to, Vector3.up);
            string turn = Mathf.Abs(signed) < 40f ? "straight" : (signed > 0f ? "right" : "left");

            var ids = new List<string>();
            ids.Add(turn == "straight" && facts.IsBlockedAhead(facts.Player.position, facts.Player.forward, 12f) ? "blocked" : turn);

            string osmName;
            if (facts.TryStreetName(facts.Objective.position, out osmName))
            {
                string clip = Bank.StreetClip(osmName);
                if (clip != null) ids.Add(clip);
            }
            ids.Add(Bank.DistanceClip(to.magnitude));
            Say(ids.ToArray());
        }

        string Side(Vector3 target)
        {
            Vector3 to = target - facts.Player.position;
            float signed = Vector3.SignedAngle(facts.Player.forward, to, Vector3.up);
            float a = Mathf.Abs(signed);
            if (a < 35f) return "ahead";
            if (a > 145f) return "behind";
            return signed > 0f ? "onright" : "onleft";
        }

        /// <summary>The one line the guide may say unasked: a wall in front of him.</summary>
        public void CheckDanger()
        {
            if (!Ready) return;
            if (facts.IsBlockedAhead(facts.Player.position, facts.Player.forward, 6f))
                Voice.DangerLine("blocked");
        }
    }
}
