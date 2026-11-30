using System.Collections;
using UnityEngine;
using BoardGame.Utils;
using Game;

namespace Reward
{
    /// <summary>
    /// Tile reward visual with hover animation and collect/restore scale tweens.
    /// </summary>
    public class FruitReward : MonoBehaviour
    {
        [SerializeField] private GameObject _model;
        public bool IsInitialized { get; private set; }
        
        private float _hoverOffset;
        private Vector3 _baseLocalPos;
        private Vector3 _defaultScale;

        public void Initialize()
        {
            _baseLocalPos = transform.localPosition;
            _defaultScale = transform.localScale;
            _hoverOffset = -Time.time - Mathf.PI / 2f;
            IsInitialized = true;
        }

        private void Update()
        {
            if (!IsInitialized)
                return;

            float normalized = (Mathf.Sin((Time.time + _hoverOffset) * GameConfigs.Instance.TileRewardHoverSpeed) + 1f) / 2f;
            float y = normalized * GameConfigs.Instance.TileRewardHoverHeight;

            transform.localPosition = new Vector3(_baseLocalPos.x, _baseLocalPos.y + y, _baseLocalPos.z);
        }

        private Coroutine _activeTween;
        private Coroutine _restoreRoutine;

        public void Collect(float duration)
        {
            CancelTweens();
            _activeTween = TweenHelper.Instance.ScaleDisappear(transform, duration);
        }

        public void Restore(float delay, float duration)
        {
            CancelTweens();
            _restoreRoutine = StartCoroutine(RestoreRoutine(delay, duration));
        }

        public void CancelTweens()
        {
            if (_activeTween != null)
            {
                TweenHelper.Instance.StopCoroutine(_activeTween);
                _activeTween = null;
            }

            if (_restoreRoutine != null)
            {
                StopCoroutine(_restoreRoutine);
                _restoreRoutine = null;
            }
        }

        private IEnumerator RestoreRoutine(float delay, float duration)
        {
            yield return new WaitForSeconds(delay);
            _activeTween = TweenHelper.Instance.ScaleAppear(transform, _defaultScale, duration);
        }
    }
}