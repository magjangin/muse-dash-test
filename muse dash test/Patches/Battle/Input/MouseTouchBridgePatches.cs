using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Il2CppAssets.Scripts.GameCore.Controller;
using Il2CppAssets.Scripts.PeroTools.Commons;
using Il2CppAssets.Scripts.PeroTools.Managers;
using Il2CppGameLogic;
using Il2CppPeroPeroGames.GlobalDefines;
using Il2CppSystem.Collections.Generic;

namespace muse_dash_test.Patches.Battle.Mechanics
{
    /// <summary>
    /// PC 환경에서 마우스 클릭 및 화면 터치 입력을 가로채어
    /// BATTLE_AIR / BATTLE_GROUND의 상호 배타적(동시 입력 충돌 방지) 판정을 보장하는 브릿지 패치 클래스입니다.
    /// 패드(게임패드/조이스틱) 연결 시에도 패드 입력을 차단하고 마우스 커서/터치스크린 우선으로 강제 전환합니다.
    /// </summary>
    [HarmonyPatch]
    public static class MouseTouchBridgePatches
    {
        /// <summary>
        /// <c>MelonPreferences.cfg</c>의 <c>EnableMobileTouch</c>가 꺼져 있으면 매 프레임 호출되는 입력·커서 훅 8개를
        /// 아예 설치하지 않습니다. 켜져 있으면(기본값) <c>config.txt</c>의 <c>모바일터치조작</c>으로 실시간 전환합니다.
        /// </summary>
        public static bool Prepare() => ModConfig.EnableMobileTouch;

        private static bool _btn0IsAir = true;
        private static bool _btn1IsAir = false;

        /// <summary>
        /// 터치 슬롯별로 "누르기 시작한 순간"의 레인(공중/지상)을 기억합니다.
        /// 누른 뒤 손가락을 반대 영역으로 끌어도 판정 레인이 바뀌지 않도록 하기 위함이며,
        /// 마우스의 _btn0IsAir / _btn1IsAir와 같은 역할입니다.
        /// </summary>
        private static readonly bool[] _touchSlotIsAir = new bool[16];
        private static readonly bool[] _touchSlotHasLane = new bool[16];
        private static int _lastSlotSyncFrame = -1;

        private static System.Collections.Generic.List<TouchContact> GetSyncedContacts()
        {
            var contacts = TouchInput.GetContacts();
            int frame = Time.frameCount;
            if (frame != _lastSlotSyncFrame)
            {
                _lastSlotSyncFrame = frame;
                uint activeMask = 0;
                for (int i = 0; i < contacts.Count; i++)
                {
                    int id = contacts[i].Id;
                    if (id >= 0 && id < _touchSlotHasLane.Length)
                    {
                        activeMask |= 1u << id;
                    }
                }
                for (int i = 0; i < _touchSlotHasLane.Length; i++)
                {
                    if ((activeMask & (1u << i)) == 0)
                    {
                        _touchSlotHasLane[i] = false;
                    }
                }
            }
            return contacts;
        }

        #region Cursor & Controller Override Patches

        private static bool loggedHideCursorError;
        private static bool loggedControllerTypeError;
        private static bool loggedButtonDownError;
        private static bool loggedButtonHoldError;
        private static bool loggedButtonUpError;

        /// <summary>
        /// 모바일 터치 모드 활성화 시 마우스 커서가 숨겨지지 않도록 항상 표시 상태를 유지합니다.
        /// </summary>
        [HarmonyPatch(typeof(HideCursor), nameof(HideCursor.Update), new Type[0])]
        [HarmonyPrefix]
        public static bool HideCursor_Update_Prefix()
        {
            try
            {
                if (ModConfig.EnableMobileTouch && InputOverlay.enableMobileTouch)
                {
                    if (!Cursor.visible) Cursor.visible = true;
                    if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                    return false;
                }
            }
            catch (Exception ex)
            {
                if (!loggedHideCursorError)
                {
                    loggedHideCursorError = true;
                    ModLogger.Error($"[MouseTouchBridgePatches] HideCursor.Update Prefix 예외: {ex}");
                }
            }
            return true;
        }

        /// <summary>
        /// 모바일 터치 모드 활성화 시 패드가 장착되어 있어도 게임 시스템이 활성 컨트롤러를 Mouse로 인식하도록 오버라이드합니다.
        /// </summary>
        [HarmonyPatch(typeof(InputManager), nameof(InputManager.controllerType), MethodType.Getter)]
        [HarmonyPrefix]
        public static bool InputManager_ControllerType_Prefix(ref InputController __result)
        {
            try
            {
                if (ModConfig.EnableMobileTouch && InputOverlay.enableMobileTouch)
                {
                    __result = InputController.Mouse;
                    return false;
                }
            }
            catch (Exception ex)
            {
                if (!loggedControllerTypeError)
                {
                    loggedControllerTypeError = true;
                    ModLogger.Error($"[MouseTouchBridgePatches] InputManager.controllerType Prefix 예외: {ex}");
                }
            }
            return true;
        }

        #endregion

        #region StandloneController Patches

        // InputManager.GetButton*은 내부에서 m_Controller.GetButton*(StandloneController)을 호출합니다.
        // 중첩 호출 동안 StandloneController 쪽 Postfix를 건너뛰어 매 프레임 동일 리스트를 두 번씩 재계산하지 않게 합니다.
        [ThreadStatic]
        private static bool _inInputManagerCall;

        [HarmonyPatch(typeof(StandloneController), nameof(StandloneController.GetButtonDown), new Type[] { typeof(MDButtonType) })]
        [HarmonyPostfix]
        public static void Standlone_GetButtonDown_Postfix(StandloneController __instance, MDButtonType buttonName, ref List<int> __result)
        {
            if (_inInputManagerCall) return;
            InjectButtonDown(buttonName, ref __result);
        }

        [HarmonyPatch(typeof(StandloneController), nameof(StandloneController.GetButton), new Type[] { typeof(MDButtonType) })]
        [HarmonyPostfix]
        public static void Standlone_GetButton_Postfix(StandloneController __instance, MDButtonType buttonName, ref List<int> __result)
        {
            if (_inInputManagerCall) return;
            InjectButtonHold(buttonName, ref __result);
        }

        [HarmonyPatch(typeof(StandloneController), nameof(StandloneController.GetButtonUp), new Type[] { typeof(MDButtonType) })]
        [HarmonyPostfix]
        public static void Standlone_GetButtonUp_Postfix(StandloneController __instance, MDButtonType buttonName, ref List<int> __result)
        {
            if (_inInputManagerCall) return;
            InjectButtonUp(buttonName, ref __result);
        }

        #endregion

        #region InputManager Patches

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButtonDown), new Type[] { typeof(MDButtonType) })]
        [HarmonyPrefix]
        public static void InputManager_GetButtonDown_Prefix() => _inInputManagerCall = true;

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButtonDown), new Type[] { typeof(MDButtonType) })]
        [HarmonyPostfix]
        public static void InputManager_GetButtonDown_Postfix(MDButtonType buttonName, ref List<int> __result)
        {
            _inInputManagerCall = false;
            InjectButtonDown(buttonName, ref __result);
        }

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButtonDown), new Type[] { typeof(MDButtonType) })]
        [HarmonyFinalizer]
        public static void InputManager_GetButtonDown_Finalizer() => _inInputManagerCall = false;

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButton), new Type[] { typeof(MDButtonType) })]
        [HarmonyPrefix]
        public static void InputManager_GetButton_Prefix() => _inInputManagerCall = true;

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButton), new Type[] { typeof(MDButtonType) })]
        [HarmonyPostfix]
        public static void InputManager_GetButton_Postfix(MDButtonType buttonName, ref List<int> __result)
        {
            _inInputManagerCall = false;
            InjectButtonHold(buttonName, ref __result);
        }

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButton), new Type[] { typeof(MDButtonType) })]
        [HarmonyFinalizer]
        public static void InputManager_GetButton_Finalizer() => _inInputManagerCall = false;

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButtonUp), new Type[] { typeof(MDButtonType) })]
        [HarmonyPrefix]
        public static void InputManager_GetButtonUp_Prefix() => _inInputManagerCall = true;

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButtonUp), new Type[] { typeof(MDButtonType) })]
        [HarmonyPostfix]
        public static void InputManager_GetButtonUp_Postfix(MDButtonType buttonName, ref List<int> __result)
        {
            _inInputManagerCall = false;
            InjectButtonUp(buttonName, ref __result);
        }

        [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetButtonUp), new Type[] { typeof(MDButtonType) })]
        [HarmonyFinalizer]
        public static void InputManager_GetButtonUp_Finalizer() => _inInputManagerCall = false;

        #endregion

        #region Core Injection Logic

        /// <summary>
        /// 이 브릿지가 손대는 버튼인지 판정합니다. <b>공중/지상 판정만</b> 다룹니다.
        ///
        /// <para><b>왜 필요한가</b>: 아래 Inject 메서드들은 원본 결과를 <c>result.Clear()</c>로 통째로 버리고
        /// 마우스·터치 입력으로 다시 채웁니다. 그런데 다시 채우는 분기는 <c>BATTLE_AIR</c>/<c>BATTLE_GROUND</c>
        /// 뿐이라, 이 가드가 없으면 <c>MDButtonType</c>의 나머지 값인 <b><c>BATTLE_FEVER</c>는 비워지기만 하고
        /// 아무도 채우지 않습니다.</b> 모바일 터치를 켠 동안 게임이 피버 입력을 영영 빈 목록으로 읽게 됩니다.</para>
        ///
        /// <para>피버는 이 모드에서 <c>AbstractFeverManager.AddFever</c>(게이지)와 인게임 UI가 따로 관리합니다.
        /// 입력 브릿지와 피버는 별개로 두고, 여기서는 원본 결과를 그대로 통과시킵니다.</para>
        /// </summary>
        private static bool IsBridgedButton(MDButtonType buttonName)
        {
            return buttonName == MDButtonType.BATTLE_AIR || buttonName == MDButtonType.BATTLE_GROUND;
        }

        private static void InjectButtonDown(MDButtonType buttonName, ref List<int> result)
        {
            if (!ModConfig.EnableMobileTouch || !InputOverlay.enableMobileTouch) return;
            if (!IsBridgedButton(buttonName)) return;

            try
            {
                if (result == null) result = new List<int>();

                // 패드(조이스틱) 및 기본 키 매핑 간섭을 100% 차단하고 마우스/터치 전용으로 동작하도록 초기화
                result.Clear();

                // 화면에 손가락이 닿아 있는 동안 Windows가 승격시킨 마우스는 버립니다.
                // 그대로 두면 손가락 하나가 터치와 마우스 양쪽으로 세어져 이중 판정이 납니다.
                bool ignoreMouse = TouchInput.ShouldIgnoreMouse();

                // 1. 마우스 좌클릭 처리 (직전 result.Clear()로 비어 있으므로 Contains 중복 검사는 불필요)
                if (!ignoreMouse && Input.GetMouseButtonDown(0))
                {
                    _btn0IsAir = CalculateIsAir(Input.mousePosition);

                    if ((_btn0IsAir && buttonName == MDButtonType.BATTLE_AIR) || (!_btn0IsAir && buttonName == MDButtonType.BATTLE_GROUND))
                    {
                        result.Add(0);
                    }
                }

                // 2. 마우스 우클릭 (연타)
                if (!ignoreMouse && Input.GetMouseButtonDown(1))
                {
                    _btn1IsAir = CalculateIsAir(Input.mousePosition);

                    if ((_btn1IsAir && buttonName == MDButtonType.BATTLE_AIR) || (!_btn1IsAir && buttonName == MDButtonType.BATTLE_GROUND))
                    {
                        result.Add(1);
                    }
                }

                // 3. 터치스크린 하드웨어 (ROG Ally, 스팀덱, 액정 태블릿, 서피스 등) 직접 화면 터치
                //    레거시 Input.touches는 Windows 스탠드얼론에서 동작하지 않으므로
                //    새 Input System의 Touchscreen을 통해 읽습니다.
                foreach (var contact in GetSyncedContacts())
                {
                    if (!contact.Began) continue;

                    bool isAir = CalculateIsAir(contact.Position);
                    if (contact.Id >= 0 && contact.Id < _touchSlotIsAir.Length)
                    {
                        _touchSlotIsAir[contact.Id] = isAir;
                        _touchSlotHasLane[contact.Id] = true;
                    }

                    if (isAir && buttonName == MDButtonType.BATTLE_AIR)
                    {
                        if (!result.Contains(contact.Id)) result.Add(contact.Id);
                    }
                    else if (!isAir && buttonName == MDButtonType.BATTLE_GROUND)
                    {
                        if (!result.Contains(contact.Id)) result.Add(contact.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!loggedButtonDownError)
                {
                    loggedButtonDownError = true;
                    ModLogger.Error($"[MouseTouchBridge] InjectButtonDown 에러 (이후 생략): {ex}");
                }
            }
        }

        private static void InjectButtonHold(MDButtonType buttonName, ref List<int> result)
        {
            if (!ModConfig.EnableMobileTouch || !InputOverlay.enableMobileTouch) return;
            if (!IsBridgedButton(buttonName)) return;

            try
            {
                if (result == null) result = new List<int>();

                // 패드 및 기본 키 매핑 간섭 차단
                result.Clear();

                bool ignoreMouse = TouchInput.ShouldIgnoreMouse();

                // 마우스 좌클릭 홀드 (점프 체공 및 롱노트 유지)
                if (!ignoreMouse && Input.GetMouseButton(0))
                {
                    if ((_btn0IsAir && buttonName == MDButtonType.BATTLE_AIR) || (!_btn0IsAir && buttonName == MDButtonType.BATTLE_GROUND))
                    {
                        result.Add(0);
                    }
                }

                // 마우스 우클릭 홀드
                if (!ignoreMouse && Input.GetMouseButton(1))
                {
                    if ((_btn1IsAir && buttonName == MDButtonType.BATTLE_AIR) || (!_btn1IsAir && buttonName == MDButtonType.BATTLE_GROUND))
                    {
                        result.Add(1);
                    }
                }

                // 터치스크린 홀드 지원 (롱노트 유지)
                foreach (var contact in GetSyncedContacts())
                {
                    if (!contact.Held) continue;

                    // 누른 순간 확정된 레인을 유지합니다. 손가락을 반대편으로 끌어도
                    // 판정 레인이 도중에 바뀌면 롱노트가 끊기기 때문입니다.
                    bool isAir = LaneOf(contact);

                    if (isAir && buttonName == MDButtonType.BATTLE_AIR)
                    {
                        if (!result.Contains(contact.Id)) result.Add(contact.Id);
                    }
                    else if (!isAir && buttonName == MDButtonType.BATTLE_GROUND)
                    {
                        if (!result.Contains(contact.Id)) result.Add(contact.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!loggedButtonHoldError)
                {
                    loggedButtonHoldError = true;
                    ModLogger.Error($"[MouseTouchBridge] InjectButtonHold 에러 (이후 생략): {ex}");
                }
            }
        }

        private static void InjectButtonUp(MDButtonType buttonName, ref List<int> result)
        {
            if (!ModConfig.EnableMobileTouch || !InputOverlay.enableMobileTouch) return;
            if (!IsBridgedButton(buttonName)) return;

            try
            {
                if (result == null) result = new List<int>();

                // 패드 및 기본 키 매핑 간섭 차단
                result.Clear();

                bool ignoreMouse = TouchInput.ShouldIgnoreMouse();

                // 마우스 좌클릭 릴리즈
                if (!ignoreMouse && Input.GetMouseButtonUp(0))
                {
                    if ((_btn0IsAir && buttonName == MDButtonType.BATTLE_AIR) || (!_btn0IsAir && buttonName == MDButtonType.BATTLE_GROUND))
                    {
                        result.Add(0);
                    }
                }

                // 마우스 우클릭 릴리즈
                if (!ignoreMouse && Input.GetMouseButtonUp(1))
                {
                    if ((_btn1IsAir && buttonName == MDButtonType.BATTLE_AIR) || (!_btn1IsAir && buttonName == MDButtonType.BATTLE_GROUND))
                    {
                        result.Add(1);
                    }
                }

                // 터치스크린 릴리즈 지원
                foreach (var contact in GetSyncedContacts())
                {
                    if (!contact.Ended) continue;

                    bool isAir = LaneOf(contact);

                    if (isAir && buttonName == MDButtonType.BATTLE_AIR)
                    {
                        if (!result.Contains(contact.Id)) result.Add(contact.Id);
                    }
                    else if (!isAir && buttonName == MDButtonType.BATTLE_GROUND)
                    {
                        if (!result.Contains(contact.Id)) result.Add(contact.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!loggedButtonUpError)
                {
                    loggedButtonUpError = true;
                    ModLogger.Error($"[MouseTouchBridge] InjectButtonUp 에러 (이후 생략): {ex}");
                }
            }
        }

        /// <summary>
        /// 접점이 속한 판정 레인을 돌려줍니다.
        /// 누르기 시작할 때 확정해 둔 값을 우선 쓰고, 슬롯이 아직 채워지지 않았거나
        /// 같은 프레임에 시작·종료가 겹친 탭(<c>Began</c>)이면 현재 좌표로 계산해 슬롯에 기록합니다.
        /// </summary>
        private static bool LaneOf(TouchContact contact)
        {
            if (contact.Id >= 0 && contact.Id < _touchSlotIsAir.Length)
            {
                if (_touchSlotHasLane[contact.Id] && !contact.Began)
                    return _touchSlotIsAir[contact.Id];

                bool isAir = CalculateIsAir(contact.Position);
                _touchSlotIsAir[contact.Id] = isAir;
                _touchSlotHasLane[contact.Id] = true;
                return isAir;
            }

            return CalculateIsAir(contact.Position);
        }

        /// <summary>
        /// PnlInputMobile 설정(좌우/상하 모드, 반전 모드)에 따라 화면 좌표가 공중(Air)인지 지상(Ground)인지 계산합니다.
        /// 게임 필드 접근을 <c>NoInlining</c>으로 분리해 업데이트로 필드가 바뀌어도 호출부 <c>try/catch</c>가 잡을 수 있게 합니다.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool CalculateIsAir(Vector2 screenPos)
        {
            bool isLeftRight = GameTouchPlay.isTouchLeftRight;
            bool isReverse = GameTouchPlay.isTouchReverse || GameTouchPlay.isReverse;

            if (isLeftRight)
            {
                // [좌우 분할 모드] 기본값: 화면 왼쪽 = 공중(Air), 오른쪽 = 지상(Ground)
                bool isLeft = screenPos.x < (Screen.width * 0.5f);
                return isReverse ? !isLeft : isLeft;
            }
            else
            {
                // [상하 분할 모드] 기본값: 화면 위쪽 = 공중(Air), 아래쪽 = 지상(Ground)
                bool isTop = screenPos.y > (Screen.height * 0.5f);
                return isReverse ? !isTop : isTop;
            }
        }

        #endregion
    }
}
