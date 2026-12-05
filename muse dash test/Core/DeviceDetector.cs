using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// UMPC(핸드헬드 PC: ROG Ally, Steam Deck, Legion Go 등) 및 하드웨어 환경을 감지하는 유틸리티 클래스입니다.
    /// </summary>
    public static class DeviceDetector
    {
        private static bool _initialized = false;
        private static bool _isUmpc = false;
        private static string _detectedModel = "Unknown PC";
        private static string _gpuName = "Unknown GPU";

        /// <summary>
        /// 현재 실행 중인 기기가 UMPC(핸드헬드 PC)인지 여부입니다.
        /// </summary>
        public static bool IsUmpc
        {
            get
            {
                if (!_initialized) Detect();
                return _isUmpc;
            }
        }

        /// <summary>
        /// 감지된 기기 모델명 또는 분류명입니다.
        /// </summary>
        public static string DetectedModel
        {
            get
            {
                if (!_initialized) Detect();
                return _detectedModel;
            }
        }

        /// <summary>
        /// 감지된 그래픽 장치명입니다.
        /// </summary>
        public static string GpuName
        {
            get
            {
                if (!_initialized) Detect();
                return _gpuName;
            }
        }

        /// <summary>
        /// 하드웨어 정보를 스캔하여 UMPC 여부를 판별합니다.
        /// </summary>
        public static void Detect()
        {
            if (_initialized) return;
            _initialized = true;

            try
            {
                ReadHardwareInfo(out string model, out string gpu, out bool hasBattery);
                string modelLower = model.ToLowerInvariant();
                string gpuLower = gpu.ToLowerInvariant();

                _gpuName = string.IsNullOrEmpty(gpu) ? "Unknown GPU" : gpu;

                // 1. 대표적인 UMPC 기기 모델명 식별
                if (modelLower.Contains("steamdeck") || modelLower.Contains("jupiter") || modelLower.Contains("galileo"))
                {
                    _isUmpc = true;
                    _detectedModel = "Valve Steam Deck";
                    return;
                }

                if (modelLower.Contains("rog ally") || modelLower.Contains("rc71l") || modelLower.Contains("rc72l"))
                {
                    _isUmpc = true;
                    _detectedModel = "ASUS ROG Ally";
                    return;
                }

                if (modelLower.Contains("legion go") || modelLower.Contains("83e1"))
                {
                    _isUmpc = true;
                    _detectedModel = "Lenovo Legion Go";
                    return;
                }

                if (modelLower.Contains("ayaneo") || modelLower.Contains("aya neo"))
                {
                    _isUmpc = true;
                    _detectedModel = "AYANEO Handheld";
                    return;
                }

                if (modelLower.Contains("gpd") || modelLower.Contains("win mini") || modelLower.Contains("win 4") || modelLower.Contains("win max"))
                {
                    _isUmpc = true;
                    _detectedModel = "GPD Handheld";
                    return;
                }

                if (modelLower.Contains("onexplayer") || modelLower.Contains("1xplayer") || modelLower.Contains("onexfly") || modelLower.Contains("aokzoe"))
                {
                    _isUmpc = true;
                    _detectedModel = "ONEXPLAYER / AOKZOE";
                    return;
                }

                if (modelLower.Contains("claw"))
                {
                    _isUmpc = true;
                    _detectedModel = "MSI Claw";
                    return;
                }

                // 2. GPU 기반 식별 (Steam Deck APU 및 핸드헬드 전용 APU)
                if (gpuLower.Contains("custom gpu 0405") || gpuLower.Contains("vangogh") || gpuLower.Contains("sephiroth"))
                {
                    _isUmpc = true;
                    _detectedModel = "Steam Deck (Custom APU)";
                    return;
                }

                // 3. 핸드헬드 전용 APU 기반 식별 (일반 노트북용 Radeon 660M/680M/780M/880M/890M 오탐 제외)
                bool isHandheldApu = gpuLower.Contains("z1 extreme") ||
                                     gpuLower.Contains("ryzen z1") ||
                                     gpuLower.Contains("z1e");

                if (isHandheldApu && hasBattery)
                {
                    _isUmpc = true;
                    _detectedModel = $"Handheld UMPC ({(!string.IsNullOrEmpty(model) ? model : gpu)})";
                    return;
                }

                // 일반 PC 또는 랩톱
                _isUmpc = false;
                _detectedModel = !string.IsNullOrEmpty(model) ? model : "Standard PC";
            }
            catch (Exception)
            {
                _isUmpc = false;
                _detectedModel = "Standard PC";
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ReadHardwareInfo(out string model, out string gpu, out bool hasBattery)
        {
            model = SystemInfo.deviceModel ?? string.Empty;
            gpu = SystemInfo.graphicsDeviceName ?? string.Empty;
            hasBattery = SystemInfo.batteryStatus != BatteryStatus.Unknown || SystemInfo.batteryLevel > 0f;
        }
    }
}
