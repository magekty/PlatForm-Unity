using UnityEngine;

namespace DeepSeaRoguelike
{
    [CreateAssetMenu(fileName = "SubmarineData_New", menuName = "DeepSeaRoguelike/Submarine Data", order = 1)]
    public class SubmarineDataSO : ScriptableObject
    {
        [Header("기체 식별 및 외형")]
        [Tooltip("UI 및 출격 선택창에 표시될 잠수정 이름")]
        public string submarineName = "노틸러스 Mk-I";

        [Tooltip("잠수정 선체 및 파츠에 적용할 대표 색상")]
        public Color bodyColor = new Color(0.95f, 0.72f, 0.18f, 1f);

        [Header("기동 및 적재 스펙")]
        [Tooltip("기본 추진 엔진 출력 (가속력)")]
        [Min(1f)]
        public float thrustForce = 14f;

        [Tooltip("무게 페널티 미적용 시 최대 이동 속도")]
        [Min(1f)]
        public float maxSpeed = 8f;

        [Tooltip("최대 화물 적재 한계 무게 (kg)")]
        [Min(10f)]
        public float maxCargoWeight = 50f;

        [Header("생존 및 심해 내압 스펙")]
        [Tooltip("기본 최대 산소 용량")]
        [Min(10f)]
        public float maxOxygen = 100f;

        [Tooltip("기본 최대 선체 내구도")]
        [Min(10f)]
        public float maxDurability = 100f;

        [Tooltip("선체 손상 없이 버틸 수 있는 안전 한계 수심 (m)")]
        [Min(50f)]
        public float safeMaxDepth = 300f;

        [Header("탐사 장비 스펙")]
        [Tooltip("전방 탐조등 조명 범위 및 크기 배율")]
        [Range(0.5f, 3.0f)]
        public float headlightScale = 1.0f;
    }
}
