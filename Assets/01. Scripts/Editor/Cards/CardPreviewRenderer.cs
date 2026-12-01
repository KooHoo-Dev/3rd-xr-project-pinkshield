using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CardShop.Cards.EditorTools
{
    /// <summary>
    /// 카드 프리팹 확인용 미리보기 이미지 (등급 5장 앞 · 비스듬히 · 뒤 · 노말/레전더리 가까이).
    /// 메뉴: Tools > CardShop > Render Card Previews → Temp/CardPreviews. 배치는 CardPrefabBuilder.BuildFromCommandLine.
    /// 12-01: CardPrefabBuilder(500줄 넘음)에서 떼어 냄 — 프리팹 조립과 확인용 렌더링은 다른 일.
    /// </summary>
    public static class CardPreviewRenderer
    {
        [MenuItem("Tools/CardShop/Render Card Previews")]
        static void RenderMenu()
        {
            Render(Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp/CardPreviews"));
        }

        public static void Render(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

            var lightGo = new GameObject("Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightGo.transform.rotation = Quaternion.Euler(30f, 20f, 0f);

            var camGo = new GameObject("Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.13f, 0.2f);
            cam.fieldOfView = 20f;
            cam.nearClipPlane = 0.01f;
            camGo.transform.position = new Vector3(0, 0, -0.42f);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabBuilder.PrefabPath);
            var sample = AssetDatabase.LoadAssetAtPath<CardData>(CardPrefabBuilder.SampleDataPath);
            var cards = new List<GameObject>();
            for (int r = 0; r < 5; r++)
            {
                var data = Object.Instantiate(sample);
                data.rarity = (CardRarity)r;
                data.element = (CardElement)(r + 1); // 불 · 물 · 땅 · 공기 · 무속성 배지를 한 번에 확인
                var card = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                card.GetComponent<Rigidbody>().isKinematic = true;
                card.transform.position = new Vector3((r - 2) * 0.075f, 0, 0);
                card.GetComponent<CardView>().Bind(data);
                foreach (var t in card.GetComponentsInChildren<TMP_Text>()) t.ForceMeshUpdate();
                cards.Add(card);
            }

            Capture(cam, Path.Combine(outDir, "card_front.png"));

            for (int r = 0; r < 5; r++) cards[r].transform.rotation = Quaternion.Euler(-12f, 28f, 0f);
            Capture(cam, Path.Combine(outDir, "card_angled.png"));

            for (int r = 0; r < 5; r++) cards[r].transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Capture(cam, Path.Combine(outDir, "card_back.png"));

            cam.fieldOfView = 14f;
            for (int r = 0; r < 5; r++) cards[r].transform.rotation = Quaternion.identity;
            camGo.transform.position = new Vector3(0, 0, -0.42f);
            for (int r = 0; r < 5; r++) cards[r].SetActive(r == 0);
            cards[0].transform.position = Vector3.zero;
            Capture(cam, Path.Combine(outDir, "card_closeup_normal.png"), 900, 1200);
            cards[0].SetActive(false);
            cards[4].SetActive(true);
            cards[4].transform.position = Vector3.zero;
            Capture(cam, Path.Combine(outDir, "card_closeup_legendary.png"), 900, 1200);

            Debug.Log($"[CardPreviewRenderer] Previews written to {outDir}");
        }

        static void Capture(Camera cam, string path, int w = 2400, int h = 800)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
