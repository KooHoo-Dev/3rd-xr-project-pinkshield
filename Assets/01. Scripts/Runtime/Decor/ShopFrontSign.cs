using System.Collections;
using System.Text;
using CardShop.UI;
using TMPro;
using UnityEngine;

namespace CardShop.Decor
{
    /// <summary>
    /// 가게 정면 큰 간판 "Slime CardShop" (DEC-027 간판 A). 평소에는 모두 켜짐.
    /// 12-03 PC 타이틀 다듬기: 네온관 테두리 · 글자 후광(<see cref="SignNeonGlow"/>)을 실행 중에 붙이고,
    /// 타이틀에서 메뉴가 먼저 뜬 뒤 <see cref="PlayIgnition"/>으로 테두리 → 글자 순서로 은은하게 점등합니다(<see cref="NeonIgnition"/> 곡선).
    /// 점등은 이 간판의 코루틴이라 타이틀 메뉴 버튼을 막지 않습니다.
    /// </summary>
    public sealed class ShopFrontSign : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] string shopName = "Slime CardShop";
        [Tooltip("첫 단어(Slime) 색")]
        [SerializeField] Color firstWordColor = UiTheme.Accent;
        [Tooltip("나머지 글자 색")]
        [SerializeField] Color restColor = UiTheme.Gold;
        [Tooltip("꺼진 글자 색")]
        [SerializeField] Color offColor = new Color(0.32f, 0.26f, 0.4f);

        /// <summary>글자 후광 진하기 (0~1, 과발광 방지로 낮게)</summary>
        const float HaloAlpha = 0.38f;

        readonly StringBuilder sb = new StringBuilder();
        float[] levels;
        float border = 1f;
        SignNeonGlow glow;
        Coroutine ignition;

        public int Length => shopName.Length;
        public bool IsIgniting => ignition != null;

        void Awake()
        {
            levels = new float[shopName.Length];
            glow = gameObject.AddComponent<SignNeonGlow>();
            glow.Build(label, transform.Find("Board"), transform.Find("Frame"), firstWordColor);
            SetLit(Length);
        }

        /// <summary>앞에서부터 count글자(와 테두리)를 바로 켭니다. 점등 중이면 멈춥니다.</summary>
        public void SetLit(int count)
        {
            StopIgnition();
            EnsureLevels();
            for (int i = 0; i < levels.Length; i++) levels[i] = i < count ? 1f : 0f;
            border = count > 0 ? 1f : 0f;
            Apply();
        }

        /// <summary>모두 켬 (타이틀이 아닐 때 · 점등 도중 출근하기를 눌렀을 때)</summary>
        public void LightAll() => SetLit(Length);

        /// <summary>테두리 → 글자 하나씩 점등을 시작합니다 (기다리지 않음).</summary>
        public void PlayIgnition(float letterGap = NeonIgnition.DefaultLetterGap)
        {
            SetLit(0);
            if (!isActiveAndEnabled) { LightAll(); return; }
            ignition = StartCoroutine(Ignite(letterGap));
        }

        IEnumerator Ignite(float letterGap)
        {
            float total = NeonIgnition.TotalTime(levels.Length, letterGap);
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                border = NeonIgnition.Level(t);
                for (int i = 0; i < levels.Length; i++)
                    levels[i] = NeonIgnition.Level(t - NeonIgnition.LetterStart(i, letterGap));
                Apply();
                yield return null;
            }
            ignition = null;
            LightAll();
        }

        void StopIgnition()
        {
            if (ignition != null) StopCoroutine(ignition);
            ignition = null;
        }

        void EnsureLevels()
        {
            if (levels == null || levels.Length != shopName.Length) levels = new float[shopName.Length];
        }

        void Apply()
        {
            if (label == null) return;
            label.text = Compose(1f, false);
            if (glow != null)
            {
                glow.SetBorder(border);
                if (glow.Halo != null) glow.Halo.text = Compose(HaloAlpha, true);
            }
        }

        // 글자마다 색 태그. 후광은 켜진 만큼만 진해지고 꺼진 글자는 투명
        string Compose(float alpha, bool haloOnly)
        {
            int firstWord = shopName.IndexOf(' ');
            sb.Clear();
            for (int i = 0; i < shopName.Length; i++)
            {
                float k = levels[i];
                Color on = (firstWord < 0 || i < firstWord) ? firstWordColor : restColor;
                Color c = haloOnly ? new Color(on.r, on.g, on.b, alpha * k) : Color.Lerp(offColor, on, k);
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(c)).Append('>').Append(shopName[i]).Append("</color>");
            }
            return sb.ToString();
        }
    }
}
