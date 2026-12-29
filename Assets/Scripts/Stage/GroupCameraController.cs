using Unity.Cinemachine;
using UnityEngine;

namespace VibeFighter
{
    public class GroupCameraController : MonoBehaviour
    {
        private const float EdgeMarginUnits = 1.70f;
        private const float FollowSmoothing = 10f;

        private Camera _cam;
        private CinemachineImpulseSource _impulseSource;
        private CinemachineCamera _vcam;

        private float _stageWidth = 14.4f;
        private float _panPos;
        private float _panDir = 1f;
        private bool _idlePanMode = true;
        private float _trauma;
        private Vector3 _basePos;

        public Camera MainCamera => _cam;
        public float ViewHalfWidth => _cam != null ? _cam.orthographicSize * _cam.aspect : 6.4f;

        public void Initialize(Camera cam, float orthoSize)
        {
            _cam = cam;
            _cam.orthographic = true;
            _cam.orthographicSize = orthoSize;
            _cam.backgroundColor = FighterPalette.BackdropDim;

            if (_cam.GetComponent<CinemachineBrain>() == null)
            {
                _cam.gameObject.AddComponent<CinemachineBrain>();
            }

            if (_vcam == null)
            {
                var vcamGo = new GameObject("MatchCinemachineCamera");
                vcamGo.transform.SetParent(transform, false);
                _vcam = vcamGo.AddComponent<CinemachineCamera>();
                _vcam.Lens.OrthographicSize = orthoSize;
                _vcam.Priority = 10;
                vcamGo.AddComponent<CinemachineImpulseListener>();
            }

            if (_impulseSource == null)
            {
                _impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();
                _impulseSource.ImpulseDefinition.ImpulseDuration = 0.22f;
                _impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            }
        }

        public void ConfigureStage(float stageWidth)
        {
            _stageWidth = stageWidth;
            _panPos = Mathf.Clamp(_stageWidth * 0.5f, ViewHalfWidth, Mathf.Max(ViewHalfWidth, _stageWidth - ViewHalfWidth));
            ApplyPosition(_panPos);
        }

        public void SetIdlePanMode(bool idlePan)
        {
            _idlePanMode = idlePan;
        }

        public void UpdateIdlePan(float unscaledDt)
        {
            if (!_idlePanMode) return;
            float halfW = ViewHalfWidth;
            float minCamX = halfW;
            float maxCamX = Mathf.Max(minCamX, _stageWidth - halfW);

            if (maxCamX - minCamX > 0.05f)
            {
                _panPos += _panDir * 0.5f * unscaledDt;
                if (_panPos >= maxCamX)
                {
                    _panPos = maxCamX;
                    _panDir = -1f;
                }
                else if (_panPos <= minCamX)
                {
                    _panPos = minCamX;
                    _panDir = 1f;
                }
            }
            else
            {
                _panPos = _stageWidth * 0.5f;
            }

            ApplyPosition(_panPos);
        }

        public void TrackFighters(FighterController p1, FighterController p2, bool snap, float dt)
        {
            if (p1 == null || p2 == null) return;

            float halfW = ViewHalfWidth;
            float minCamX = halfW;
            float maxCamX = Mathf.Max(minCamX, _stageWidth - halfW);
            float midpoint = (p1.PosX + p2.PosX) * 0.5f;
            float targetX = Mathf.Clamp(midpoint, minCamX, maxCamX);

            float nextX = snap ? targetX : Mathf.Lerp(_basePos.x, targetX, 1f - Mathf.Exp(-FollowSmoothing * dt));
            ApplyPosition(nextX);

            float leftWall = nextX - halfW + EdgeMarginUnits;
            float rightWall = nextX + halfW - EdgeMarginUnits;
            p1.SetHorizontalBounds(leftWall, rightWall);
            p2.SetHorizontalBounds(leftWall, rightWall);
        }

        public void TriggerShake(float intensity)
        {
            _trauma = Mathf.Min(1f, _trauma + intensity);
            if (_impulseSource != null)
            {
                Vector3 vel = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.8f, 0.8f), 0f) * intensity * 0.35f;
                _impulseSource.GenerateImpulseWithVelocity(vel);
            }
        }

        void LateUpdate()
        {
            if (_trauma > 0f && _vcam != null)
            {
                _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 3.5f);
            }
        }

        void ApplyPosition(float camX)
        {
            _basePos = new Vector3(camX, 0f, -10f);
            if (_vcam != null) _vcam.transform.position = _basePos;
            else if (_cam != null) _cam.transform.position = _basePos;
        }
    }
}
