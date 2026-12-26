using System;
using UnityEngine;

namespace SanAndreasUnity.Accessibility
{
    /// <summary>
    /// Two hands, whole screen, no buttons to find.
    /// Left half: put a finger down and drag to walk.
    /// Right half: one tap = where am I, two taps = who is near, two fingers = what is around, three fingers = the way.
    /// A resting thumb does nothing: an ask only counts if the fingers were short and still.
    /// </summary>
    public class AccessibleInput : MonoBehaviour
    {
        public static AccessibleInput Instance { get; private set; }

        [Tooltip("Longer than this and it is a hand resting on the glass, not a tap.")]
        public float tapMaxSeconds = 0.35f;
        [Tooltip("Further than this and it was a drag, not a tap.")]
        public float tapMaxPixels = 24f;
        [Tooltip("Two taps must land within this window to count as one ask.")]
        public float doubleTapSeconds = 0.45f;

        /// <summary>Left hand, -1..1 on both axes. x sideways, y forward.</summary>
        public Vector2 Move { get; private set; }
        public bool Running { get; private set; }

        public event Action AskWhereAmI;
        public event Action AskWhoIsNear;
        public event Action AskWhatIsAround;
        public event Action AskDirections;

        int _moveFinger = -1;
        Vector2 _moveStart;

        // right hand, decided when the fingers leave the glass
        int _rightMax;
        float _rightDownAt;
        Vector2 _rightDownPos;
        bool _rightStill;

        int _pendingTaps;
        float _lastTapAt = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("AccessibleInput");
            DontDestroyOnLoad(go);
            go.AddComponent<AccessibleInput>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Update()
        {
            Move = Vector2.zero;
            Running = false;

            int rightNow = 0;
            bool anyRightDown = false;
            bool beganRight = false;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                bool isLeft = t.position.x < Screen.width * 0.5f;

                if (isLeft)
                {
                    HandleLeft(t);
                    continue;
                }

                if (t.phase == TouchPhase.Began)
                {
                    beganRight = true;
                    if (_rightMax == 0) { _rightDownAt = Time.unscaledTime; _rightDownPos = t.position; _rightStill = true; }
                    if (Vector2.Distance(t.position, _rightDownPos) > tapMaxPixels) _rightStill = false;
                }

                if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled)
                {
                    rightNow++;
                    anyRightDown = true;
                }
            }

            if (beganRight) _rightMax = Mathf.Max(_rightMax, rightNow);

            if (!anyRightDown && _rightMax > 0)
            {
                FinishRightHand();
            }
        }

        void HandleLeft(Touch t)
        {
            if (t.phase == TouchPhase.Began && _moveFinger == -1)
            {
                _moveFinger = t.fingerId;
                _moveStart = t.position;
            }
            if (t.fingerId != _moveFinger) return;

            Vector2 d = (t.position - _moveStart) / Mathf.Max(1f, Screen.height * 0.18f);
            Move = new Vector2(Mathf.Clamp(d.x, -1f, 1f), Mathf.Clamp(d.y, -1f, 1f));
            Running = Move.magnitude > 0.8f;

            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) _moveFinger = -1;
        }

        void FinishRightHand()
        {
            int fingers = _rightMax;
            _rightMax = 0;

            float held = Time.unscaledTime - _rightDownAt;
            bool wasATap = _rightStill && held <= tapMaxSeconds;

            if (fingers >= 3)
            {
                _pendingTaps = 0;
                if (AskDirections != null) AskDirections();
                return;
            }
            if (fingers == 2)
            {
                _pendingTaps = 0;
                if (AskWhatIsAround != null) AskWhatIsAround();
                return;
            }
            if (!wasATap) { _pendingTaps = 0; return; }

            if (Time.unscaledTime - _lastTapAt > doubleTapSeconds) _pendingTaps = 0;
            _pendingTaps++;
            _lastTapAt = Time.unscaledTime;

            if (_pendingTaps >= 2)
            {
                _pendingTaps = 0;
                CancelInvoke("FireWhereAmI");
                if (AskWhoIsNear != null) AskWhoIsNear();
            }
            else
            {
                CancelInvoke("FireWhereAmI");
                Invoke("FireWhereAmI", doubleTapSeconds);
            }
        }

        void FireWhereAmI()
        {
            if (_pendingTaps != 1) return;
            _pendingTaps = 0;
            if (AskWhereAmI != null) AskWhereAmI();
        }
    }
}
