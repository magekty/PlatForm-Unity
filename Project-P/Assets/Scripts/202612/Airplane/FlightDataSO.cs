using UnityEngine;

[CreateAssetMenu(fileName = "DefaultFlightData", menuName = "FlightSim/Flight Data", order = 1)]
public class FlightDataSO : ScriptableObject
{
    [Header("1. 엔진 및 속도 제원 (Engine & Speed)")]
    [Tooltip("Space 키를 누르고 있을 때 가해지는 전진 추력")]
    public float thrustForce = 18f;

    [Tooltip("비행기 최대 속도")]
    public float maxSpeed = 38f;

    [Tooltip("이 속도에 도달하면 양력이 중력을 이기고 자동으로 부유(이륙) 시작")]
    public float minTakeoffSpeed = 14f;

    [Tooltip("공중에서 양력을 잃고 하강(실속)하기 시작하는 기준 속도")]
    public float stallSpeed = 10.5f;

    [Header("2. 공력 및 자동 부유/기수 제어 (Aerodynamics & Pitch)")]
    [Tooltip("양력 계수 (1.0 초과 시 이륙 속도 도달 후 Space 홀드만으로 자연스럽게 부양)")]
    public float liftCoefficient = 1.18f;

    [Tooltip("이륙 속도 도달 시 별도 방향키 입력이 없어도 자연스럽게 들리는 기본 이륙 기수 각도")]
    public float autoTakeoffPitchAngle = 7.5f;

    [Tooltip("위/아래 방향키 입력 시 기수 회전 속도 (도/초)")]
    public float pitchSpeed = 65f;

    [Tooltip("최대 상승 기수 각도")]
    public float maxPitchAngle = 45f;

    [Tooltip("최대 하강 기수 각도")]
    public float minPitchAngle = -45f;

    [Tooltip("지상 활주 중 추력을 껐을 때 감속 저항")]
    public float groundDrag = 1.6f;

    [Tooltip("공중 비행 중 추력을 껐을 때 공기 저항")]
    public float airDrag = 0.35f;

    [Header("3. 카메라 추적 및 동적 줌 (Camera & Dynamic Zoom)")]
    [Tooltip("정지/저속 상태 기본 카메라 시야 크기")]
    public float baseCameraOrthoSize = 6.5f;

    [Tooltip("최고 속도 도달 시 확장되는 최대 카메라 시야 크기")]
    public float maxCameraOrthoSize = 15.5f;

    [Tooltip("카메라 위치 추적 지연 시간 (SmoothDamp)")]
    public float followSmoothTime = 0.12f;

    [Tooltip("기본 전방 시야 확보 오프셋 (X축)")]
    public float baseLookAheadX = 3.5f;

    [Tooltip("고속 비행 시 최대 전방 시야 확보 오프셋 (X축)")]
    public float maxSpeedLookAheadX = 9.5f;

    [Tooltip("비행기 기준 카메라 수직 오프셋 (Y축)")]
    public float verticalOffset = 1.6f;

    [Tooltip("카메라 최소 Y 좌표 제한")]
    public float minCameraY = 1.8f;

    [Tooltip("속도 변화에 따른 카메라 줌 전환 속도")]
    public float zoomSmoothSpeed = 4.0f;

    [Tooltip("급가속 시 추가 줌아웃 가중치")]
    public float accelerationZoomFactor = 0.2f;

    [Header("4. 무한 바닥 및 배경 생성 규격 (Infinite World Streamer)")]
    [Tooltip("무한 반복되는 바닥 청크 1개의 가로 길이")]
    public float groundChunkWidth = 60f;

    [Tooltip("동시에 유지할 바닥 청크 개수 (홀수 권장, 비행기 좌우로 자동 재배치)")]
    public int groundChunkCount = 7;

    [Tooltip("활주로 거리 눈금 간격 (미터)")]
    public float markerInterval = 25f;

    [Tooltip("하늘에 무한 순환 배치할 구름 그룹 개수")]
    public int cloudPoolCount = 50;

    [Tooltip("비행기 기준 구름이 순환 배치되는 좌우 반경")]
    public float cloudHorizontalRange = 160f;

    [Tooltip("구름 생성 최소 고도 (시작 지면 기준 상대 높이)")]
    public float cloudMinHeight = 6f;

    [Tooltip("구름 생성 최대 고도 (시작 지면 기준 상대 높이)")]
    public float cloudMaxHeight = 110f;
}
