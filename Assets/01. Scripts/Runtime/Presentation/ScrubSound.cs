using CardShop.Cards;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 대걸레 문지르기 소리 하나 (대걸레 소리 수정 12-03). 얼룩이 문질릴 때마다 <see cref="Rub"/>를 부르면,
    /// 문지르는 동안 이어지는 걸레질 소리를 내고 멈추면 서서히 줄입니다.
    /// 예전에는 얼룩마다 소리를 붙여서, PC처럼 빨리 문질러 얼룩이 1초 안에 지워지면 소리가 커지기도 전에 얼룩과 함께 꺼졌음.
    /// 그래서 소리는 얼룩과 따로 살아 있는 오브젝트 하나가 내고, 마지막으로 문지른 자리를 따라갑니다.
    /// 클립(MopScrub_01.ogg)은 앞 1.3초가 거의 조용해서(-29dB), 그 뒤만 잘라 만든 클립을 반복합니다
    /// (재생 중 AudioSource.time으로 건너뛰는 방식은 다시 틀 때마다 맨 앞이 잠깐 나와 믿을 수 없었음).
    /// </summary>
    public sealed class ScrubSound : MonoBehaviour
    {
        const float FadeIn = 0.08f;      // 문지르기 시작하면 이만큼(초) 만에 커짐
        const float FadeOut = 0.25f;     // 멈추면 이만큼 만에 작아짐 (11-21 S4: 이어지는 한 줄 소리)
        const float Hold = 0.12f;        // 마지막 문지름 뒤 이만큼은 계속 문지르는 중으로 봄 (프레임마다 끊기지 않게)
        const float QuietIntro = 1.3f;   // 클립 앞 조용한 부분 (초, 잘라 냄)
        const float Spatial = 0.6f;      // 바닥 얼룩은 몸 앞이라 반쯤만 3D (너무 멀게 들리지 않게)

        static ScrubSound instance;
        AudioSource source;
        float lastRub = -1f;

        /// <summary>이번 프레임에 position의 얼룩이 문질렸음</summary>
        public static void Rub(Vector3 position)
        {
            if (instance == null) instance = Create();
            if (instance == null) return;
            instance.transform.position = position;
            instance.lastRub = Time.time;
        }

        static ScrubSound Create()
        {
            var go = new GameObject("ScrubSound");
            AudioSource src = Sfx.CreateLoop(SoundId.MopScrub, go);
            if (src == null) { Destroy(go); return null; } // 칸이 비면 소리 없이
            src.clip = TrimIntro(src.clip, QuietIntro);
            src.spatialBlend = Spatial;
            var s = go.AddComponent<ScrubSound>();
            s.source = src;
            return s;
        }

        void Update()
        {
            bool rubbing = lastRub >= 0f && Time.time - lastRub < Hold;
            float full = Sfx.LoopVolume(SoundId.MopScrub);
            float speed = full / (rubbing ? FadeIn : FadeOut);
            source.volume = Mathf.MoveTowards(source.volume, rubbing ? full : 0f, speed * Time.unscaledDeltaTime);
            if (source.volume > 0f && !source.isPlaying) source.Play();
            else if (source.volume <= 0f && source.isPlaying) source.Pause(); // 다음 문지르기는 멈춘 자리부터 (UnPause 대신 Play도 잘린 클립이라 조용한 앞부분 없음)
        }

        // 클립의 앞 seconds초를 잘라 낸 새 클립. 클립을 읽을 수 없으면(스트리밍 등) 원래 클립 그대로
        static AudioClip TrimIntro(AudioClip clip, float seconds)
        {
            if (clip == null || clip.loadType != AudioClipLoadType.DecompressOnLoad) return clip;
            if (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData()) return clip;
            int skip = Mathf.Min(Mathf.RoundToInt(seconds * clip.frequency), clip.samples / 2); // 짧은 클립이면 절반까지만
            int length = clip.samples - skip;
            if (skip <= 0 || length <= 0) return clip;
            var data = new float[length * clip.channels];
            if (!clip.GetData(data, skip)) return clip;
            AudioClip trimmed = AudioClip.Create(clip.name + "_NoIntro", length, clip.channels, clip.frequency, false);
            trimmed.SetData(data, 0);
            return trimmed;
        }
    }
}
