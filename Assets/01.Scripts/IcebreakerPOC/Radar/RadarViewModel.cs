using System;
using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 게임 레이더 데이터를 UI가 바로 소비 가능한 프레젠테이션 데이터로 변환한다.
    /// </summary>
    public sealed class RadarViewModel : MonoBehaviour
    {
        private readonly List<RadarDetection> _detections = new();

        public event Action Changed;
        public IReadOnlyList<RadarDetection> Detections => _detections;

        /// <summary>
        /// 게임 데이터 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RadarScanUpdated += HandleRadarScanUpdated;
        }

        /// <summary>
        /// 비활성화 시 게임 데이터 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RadarScanUpdated -= HandleRadarScanUpdated;
        }

        /// <summary>
        /// 센서의 재사용 리스트를 UI 생명주기와 분리하기 위해 로컬 리스트에 복사한다.
        /// </summary>
        private void HandleRadarScanUpdated(IReadOnlyList<RadarDetection> detections)
        {
            _detections.Clear();
            if (detections != null)
            {
                for (int i = 0; i < detections.Count; i++)
                {
                    _detections.Add(detections[i]);
                }
            }

            Changed?.Invoke();
        }
    }
}
