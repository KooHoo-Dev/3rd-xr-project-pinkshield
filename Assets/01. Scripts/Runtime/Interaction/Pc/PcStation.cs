using System;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>작업 자리 종류 (12-03 ③). 키 뜻(<see cref="PcStationKeys"/>) · 키 줄(<see cref="PcKeyGuide"/>)이 이 값 하나로 갈림</summary>
    public enum PcStationKind
    {
        PackTear = 0, // 팩 개봉 (Space 꾹 · 좌클릭 드래그로 뜯기)
        Checkout = 1, // 계산 (E 꾹 = 스캐너, Space = 결제, F 안 씀)
        Rack = 2,     // 팩 꽂이 (우클릭 = 꺼내기)
    }

    /// <summary>
    /// PC "작업 자리" 한 곳 (12-03 어지럼 줄이기): 계산 · 팩 개봉 · 팩 꽂이처럼 정밀하게 하는 일은 시점을 고정하고 커서를 풀어 마우스로 합니다.
    /// 모니터 · 바인더(화면 UI를 누르는 자리)와 달리 <b>손 레이가 3D 물건도 가리킴</b> (<see cref="PhysicsRay"/>).
    /// <see cref="PcFocusView.Begin"/>에 넘기면 카메라가 그 자리로 가고, Esc · (선택) 오른쪽 클릭으로 나옴.
    /// </summary>
    public sealed class PcStation
    {
        /// <summary>카메라가 가 있을 자리 · 방향 (월드)</summary>
        public Vector3 ViewPosition;
        public Quaternion ViewRotation = Quaternion.identity;
        /// <summary>자리 종류 (12-03 ③). 아래 E · Space · 우클릭 꺼내기 표시는 이 값에서 나옴 — 표시끼리 어긋나지 않게</summary>
        public PcStationKind Kind = PcStationKind.PackTear;
        /// <summary>이 물체가 꺼지거나 사라지면 자동으로 나옴. null이면 보지 않음</summary>
        public Transform Watch;
        /// <summary>오른쪽 클릭으로 나올지. 팩 꽂이는 오른쪽 클릭이 "꺼내기"라 false (Esc · [돌아가기]로만 나옴)</summary>
        public bool RightClickExits = true;
        /// <summary>오른쪽 위 안내 문구. null이면 RightClickExits에 맞춰 기본 문구</summary>
        public string Hint;
        /// <summary>손 레이가 3D 물건(스캐너 · 팩 · 카드)도 가리킴. false면 화면 UI만 (모니터 · 바인더)</summary>
        public bool PhysicsRay = true;
        /// <summary>E를 누르는 동안 스캐너를 손에 듦 (놓으면 거치대로). 이때 E는 집기 키로 쓰이지 않음 (계산 작업 자리)</summary>
        public bool EHoldsScanner => Kind == PcStationKind.Checkout;
        /// <summary>Space는 쓰기(누름 버튼 · 스캔)가 아니라 이 자리의 "결제"에 쓰임 (PcHand가 Space를 쓰기에서 뺌)</summary>
        public bool SpaceIsPay => Kind == PcStationKind.Checkout;
        /// <summary>오른쪽 클릭 = 가리킨 꽂이 팩을 칸에서 꺼내 듦 (팩 꽂이 작업 자리)</summary>
        public bool RightClickTakesBack => Kind == PcStationKind.Rack;
        /// <summary>나올 때 한 번 (스캐너 되돌리기 같은 뒷정리)</summary>
        public Action Exited;

        /// <summary>
        /// 가로 · 세로 크기(size)의 판이 시야에 꽉 차게(margin 여백) 정면으로 보이는 카메라 자리를 계산 (순수 계산, 테스트됨).
        /// facing = 판에서 카메라 쪽으로 향하는 방향, up = 판의 위쪽.
        /// </summary>
        public static void Fit(Vector3 center, Vector3 facing, Vector3 up, Vector2 size, float fovDeg, float aspect, float margin,
            out Vector3 position, out Quaternion rotation)
        {
            float tanV = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * Mathf.Max(0.1f, aspect);
            float d = Mathf.Max(size.y * 0.5f / tanV, size.x * 0.5f / tanH) * margin;
            position = center + facing.normalized * d;
            rotation = Quaternion.LookRotation(-facing, up);
        }
    }
}
