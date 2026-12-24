using UnityEngine;

namespace DeepSeaRoguelike
{
    [CreateAssetMenu(fileName = "PilotData_New", menuName = "DeepSeaRoguelike/Pilot Data", order = 2)]
    public class PilotDataSO : ScriptableObject
    {
        [Header("탐험가 식별 정보")]
        [Tooltip("출격 선택창에 표시될 탐험가 이름")]
        public string pilotName = "베테랑 조종사";

        [Header("생존 및 물리 보정 패시브")]
        [Tooltip("산소 소모 감소율 (0.0 = 0%, 0.5 = 50% 감소)")]
        [Range(0f, 0.5f)]
        public float oxygenSavePercent = 0.10f;

        [Tooltip("화물 무게로 인한 침강 및 감속 페널티 감소율 (0.0 = 0%, 0.5 = 50% 완화)")]
        [Range(0f, 0.5f)]
        public float weightPenaltyReducePercent = 0.10f;

        [Header("탐사 및 정산 보너스")]
        [Tooltip("귀환 성공 시 보물 정산 골드 추가 획득 비율 (예: 0.25 = +25%)")]
        [Range(0f, 1.0f)]
        public float goldBonusPercent = 0.15f;

        [Tooltip("음파 탐지(Sonar) 스킬 재사용 대기시간 감소율 (예: 0.20 = 20% 단축)")]
        [Range(0f, 0.6f)]
        public float sonarCooldownReducePercent = 0.10f;
    }
}
