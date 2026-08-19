using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 특정 귀환 지점에 쇄빙선이 들어오면 RunManager에 정상 귀환을 이벤트로 요청한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ReturnZone : MonoBehaviour
    {
        [SerializeField, Tooltip("귀환 트리거를 사용할 쇄빙선 태그입니다.")]
        private string _requiredTag = "Player";

        /// <summary>
        /// 지정 태그의 쇄빙선이 트리거에 진입하면 직접 참조 없이 귀환 이벤트만 발행한다.
        /// </summary>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!string.IsNullOrEmpty(_requiredTag) && other.CompareTag(_requiredTag))
            {
                GameplayEvents.RequestRunComplete();
            }
        }
    }
}
