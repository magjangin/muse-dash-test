using UnityEngine;

namespace muse_dash_test
{
    public static class HealthBarFinder
    {
        // 체력바 관련 오브젝트 이름들
        private static readonly string[] HealthBarNames = {
            "TxtHealthValue", "HealthValue", "UIValue", "SldHp", "ImgHpBg",
            "Slider_Hp", "HealthBar", "HP_Slider", "HpSlider", "Health_Slider",
            "Slider_Health", "HPBar", "HealthBar_Slider", "Health", "HP", "Hp"
        };

        // 직전에 찾은 체력바 오브젝트를 캐싱합니다. GameObject.Find는 씬 전체를 순회하는
        // 고비용 호출이라, 0.1초 주기로 이름 16개를 매번 검색하면 게임플레이 중 렉을 유발합니다.
        // 미발견 시에도 짧은 쿨다운(0.5초)을 두어 체력바가 숨겨진 특수 연출 중 초당 160회 탐색을 막습니다.
        private const float RetrySearchIntervalSeconds = 0.5f;
        private static GameObject cachedHealthBar;
        private static UnityEngine.UI.Text cachedHealthText;
        private static float nextSearchTime;
        private static float nextTextSearchTime;

        public static void ResetCache()
        {
            cachedHealthBar = null;
            cachedHealthText = null;
            nextSearchTime = 0f;
            nextTextSearchTime = 0f;
        }

        public static GameObject FindHealthBar()
        {
            // 캐시가 살아 있고 활성 상태(풀링으로 비활성화되지 않음)면 검색을 건너뜁니다.
            // 파괴되었으면 Unity의 == 오버로드로 null 처리되어 자동으로 재탐색합니다.
            if (cachedHealthBar != null && cachedHealthBar.activeInHierarchy)
            {
                return cachedHealthBar;
            }

            float now = Time.unscaledTime;
            if (now < nextSearchTime)
            {
                return null;
            }
            nextSearchTime = now + RetrySearchIntervalSeconds;

            foreach (string name in HealthBarNames)
            {
                var obj = GameObject.Find(name);
                if (obj != null)
                {
                    cachedHealthBar = obj;
                    nextSearchTime = 0f;
                    return obj;
                }
            }

            cachedHealthBar = null;
            return null;
        }

        public static UnityEngine.UI.Text FindHealthText()
        {
            var healthBar = FindHealthBar();
            if (healthBar == null)
            {
                cachedHealthText = null;
                return null;
            }

            if (cachedHealthText != null && cachedHealthText.gameObject != null && cachedHealthText.gameObject.activeInHierarchy)
            {
                return cachedHealthText;
            }

            float now = Time.unscaledTime;
            if (now < nextTextSearchTime)
            {
                return null;
            }
            nextTextSearchTime = now + RetrySearchIntervalSeconds;

            cachedHealthText = healthBar.GetComponentInChildren<UnityEngine.UI.Text>();
            if (cachedHealthText != null)
            {
                nextTextSearchTime = 0f;
            }
            return cachedHealthText;
        }
    }
}
