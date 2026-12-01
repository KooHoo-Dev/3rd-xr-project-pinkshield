using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace CardShop.Cards.EditorTools
{
    /// <summary>
    /// 카드 프리팹과 관련 에셋(메시, 머티리얼, 등급 스타일, 샘플 데이터)을 만듭니다.
    /// 메뉴: Tools > CardShop > Build Card Prefab
    /// 이미 있는 스타일·데이터·머티리얼은 덮어쓰지 않으므로 조정한 값이 유지됩니다.
    /// </summary>
    public static class CardPrefabBuilder
    {
        public const float Width = CardView.Width;
        public const float Height = CardView.Height;
        const float Thickness = CardView.Thickness;

        const string ArtDir = "Assets/04. Art/Cards";
        const string MatDir = "Assets/05. Shaders/Cards/Materials";
        const string BackTexPath = ArtDir + "/Back/card_back_placeholder.png";
        const string ElementIconsPath = ArtDir + "/Icons/element_icons.png";
        internal const string PrefabPath = "Assets/03. Prefabs/Cards/Card.prefab";
        const string DataDir = "Assets/02. Data/Cards";
        const string StylesPath = DataDir + "/CardRarityStyles.asset";
        internal const string SampleDataPath = DataDir + "/F_N1.asset";
        const string SampleCharPath = ArtDir + "/Char/F_N1_char.png";
        const string FontPath = DataPaths.Font;

        [MenuItem("Tools/CardShop/Build Card Prefab")]
        public static void Build()
        {
            DataPaths.EnsureFolder(ArtDir + "/Meshes");
            DataPaths.EnsureFolder(MatDir);
            DataPaths.EnsureFolder(ArtDir + "/Back");
            DataPaths.EnsureFolder("Assets/03. Prefabs/Cards");
            DataPaths.EnsureFolder(DataDir);

            Mesh mesh = CardMeshBuilder.BuildAndSave(ArtDir + "/Meshes/CardMesh.asset");
            Texture2D backTex = EnsureBackTexture();
            Material front = EnsureMaterial("CardFront", "CardShop/CardFront", null, Color.white);
            Material back = EnsureMaterial("CardBack", "CardShop/CardSimple", backTex, Color.white);
            Material edge = EnsureMaterial("CardEdge", "CardShop/CardSimple", null, new Color(0.96f, 0.95f, 0.92f));
            CardRarityStyles styles = EnsureStyles();
            CardData sample = EnsureSampleData();

            GameObject root = CreateCardObject(mesh, new[] { front, back, edge }, styles, sample);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            Debug.Log($"[CardPrefabBuilder] Built {PrefabPath}");
        }

        // ---------------------------------------------------------------- Assets

        static Material EnsureMaterial(string name, string shaderName, Texture tex, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            mat = new Material(Shader.Find(shaderName)) { name = name };
            if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>카드 뒷면 임시 텍스처 (보라·청록 그라데이션 + 금색 원 + 슬라임 얼굴). 실제 아트가 오면 교체.</summary>
        static Texture2D EnsureBackTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(BackTexPath);
            if (existing != null) return existing;

            const int w = 512, h = 716;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var violet = new Color(0.27f, 0.16f, 0.45f);
            var teal = new Color(0.1f, 0.45f, 0.5f);
            var gold = new Color(0.95f, 0.78f, 0.35f);
            var slime = new Color(0.55f, 0.85f, 0.75f);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w, v = (float)y / h;
                    Vector2 p = new Vector2((u - 0.5f) * w, (v - 0.5f) * h);
                    float dist = p.magnitude;
                    float ang = Mathf.Atan2(p.y, p.x);
                    Color c = Color.Lerp(teal, violet, v);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 8f)), 6f) * Mathf.Clamp01(1f - dist / 420f);
                    c = Color.Lerp(c, c * 1.35f, rays);
                    if (Mathf.Abs(dist - 150f) < 7f) c = gold;
                    if (dist < 120f)
                    {
                        // 슬라임 얼굴: 아래가 넓은 젤리 + 두 눈 + 하이라이트
                        Vector2 q = new Vector2(p.x, p.y + 15f);
                        float body = (q.x * q.x) / (95f * 95f) + (q.y * q.y) / (80f * 80f) * (q.y > 0 ? 1.3f : 1f);
                        c = body < 1f ? slime : Color.Lerp(c, violet * 0.7f, 0.6f);
                        if (body < 1f)
                        {
                            if ((p - new Vector2(-32f, 5f)).magnitude < 12f || (p - new Vector2(32f, 5f)).magnitude < 12f)
                                c = new Color(0.12f, 0.1f, 0.18f);
                            if ((p - new Vector2(-28f, 10f)).magnitude < 4f || (p - new Vector2(36f, 10f)).magnitude < 4f)
                                c = Color.white;
                        }
                    }
                    if (u < 0.035f || u > 0.965f || v < 0.025f || v > 0.975f) c = gold * 0.9f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(BackTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(BackTexPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(BackTexPath);
        }

        static CardRarityStyles EnsureStyles()
        {
            var styles = AssetDatabase.LoadAssetAtPath<CardRarityStyles>(StylesPath);
            if (styles != null) return styles;

            styles = ScriptableObject.CreateInstance<CardRarityStyles>();
            styles.styles = new[]
            {
                new CardRarityStyles.Style
                {
                    label = "노말", frameColor = new Color(0.80f, 0.80f, 0.82f), accentColor = new Color(0.62f, 0.62f, 0.68f),
                },
                new CardRarityStyles.Style
                {
                    label = "레어", frameColor = new Color(0.62f, 0.78f, 0.95f), accentColor = new Color(0.78f, 0.9f, 1f),
                    frameSparkle = 0.6f,
                },
                new CardRarityStyles.Style
                {
                    label = "수퍼레어", frameColor = new Color(0.72f, 0.6f, 0.95f), accentColor = new Color(0.92f, 0.78f, 1f),
                    frameSparkle = 0.8f, artHolo = 0.8f,
                },
                new CardRarityStyles.Style
                {
                    label = "유니크", frameColor = new Color(0.93f, 0.74f, 0.35f), accentColor = new Color(1f, 0.86f, 0.45f),
                    fullArt = true, charScale = 1.15f, charOffsetY = 0.12f,
                    frameSparkle = 1f, artHolo = 0.9f, scrollPattern = 0.7f, rim = 0.6f,
                },
                new CardRarityStyles.Style
                {
                    label = "레전더리", frameColor = new Color(0.95f, 0.5f, 0.32f), accentColor = new Color(1f, 0.78f, 0.38f),
                    fullArt = true, popOut = true, charScale = 1.35f, charOffsetY = 0.14f,
                    frameSparkle = 1f, artHolo = 1f, scrollPattern = 1f, rim = 1f, glow = 1f,
                },
            };
            styles.elementColors = new[]
            {
                new Color(0.7f, 0.7f, 0.72f),  // None
                new Color(1f, 0.55f, 0.25f),   // Fire
                new Color(0.3f, 0.75f, 0.9f),  // Water
                new Color(0.65f, 0.6f, 0.3f),  // Earth
                new Color(0.7f, 0.8f, 1f),     // Air
                new Color(1f, 0.75f, 0.8f),    // Neutral
            };
            AssetDatabase.CreateAsset(styles, StylesPath);
            return styles;
        }

        static CardData EnsureSampleData()
        {
            var data = AssetDatabase.LoadAssetAtPath<CardData>(SampleDataPath);
            if (data != null) return data;

            data = ScriptableObject.CreateInstance<CardData>();
            data.id = "F-N1";
            data.kind = CardKind.Slime;
            data.element = CardElement.Fire;
            data.rarity = CardRarity.Normal;
            data.displayName = "불씨 슬라임";
            data.description = "머리 위의 작은 불꽃은 기분이 좋을 때 더 밝게 타오른다.";
            data.basePrice = 1;
            data.character = AssetDatabase.LoadAssetAtPath<Texture2D>(SampleCharPath);
            AssetDatabase.CreateAsset(data, SampleDataPath);
            return data;
        }

        // ---------------------------------------------------------------- Prefab

        static GameObject CreateCardObject(Mesh mesh, Material[] materials, CardRarityStyles styles, CardData sample)
        {
            var root = new GameObject("Card");

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.01f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(Width, Height, 0.004f);

            var grab = root.AddComponent<XRGrabInteractable>();
            grab.useDynamicAttach = true;
            // 손(Default)으로 잡히고, Card 층만 받는 바인더 표지 소켓에도 꽂히도록
            grab.interactionLayers = CardShop.Interaction.CardInteractionLayers.DefaultAndCard;

            // 메시와 글자는 "Visual" 아래에 둡니다. 공개 연출이 Visual만 뒤집어 앞/뒤를 바꿉니다 (CardRevealView).
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var meshGo = new GameObject("Mesh");
            meshGo.transform.SetParent(visual, false);
            meshGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = meshGo.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) Debug.LogWarning($"[CardPrefabBuilder] Font not found: {FontPath}");

            // 글꼴 (12-01): 이름 · 번호 = 주아(둥근 제목체), 설명 · 정보 = G마켓 산스 Medium. 없으면 기존 Noto
            TMP_FontAsset titleFont = CardFontAssets.Title() ?? font;
            TMP_FontAsset bodyFont = CardFontAssets.Body() ?? font;

            // 위치는 카드 UV(0~1) 기준 사각형. 배치는 카드 캔버스 v2 (CardFront.shader의 띠 · 배지 · 바닥 줄과 맞춤)
            // 정보 줄은 가짜 기울임을 뺌 (한글 글꼴에 기울임체가 없어 TMP가 비틀어 찌그러져 보였음, 12-01)
            TMP_Text nameText = CreateText(visual, "Text_Name", titleFont, new Rect(0.075f, 0.885f, 0.73f, 0.07f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            // 글 배치 (12-01 저녁, 카드_앞면_UI_개선_제안 3-3): 카드마다 글 크기가 달라 보이던 문제 →
            //  · 정보 · 설명은 같은 왼쪽 선(그림 창 안쪽 0.085), 번호는 같은 오른쪽 선(0.915)
            //  · 설명은 정보 줄 아래 간격을 두고 시작(0.345)해 늘 같은 자리에서 첫 줄이 시작
            //  · 크기는 사실상 고정: 자동 크기 범위를 좁혀(최대 = 거의 모든 카드 크기) 50장이 같은 크기 · 3줄 안
            //    (G마켓 산스로 50장 설명을 재 보니 0.26이면 모두 3줄 이내. 넘치는 카드만 조금 줄어듦)
            TMP_Text infoText = CreateText(visual, "Text_Info", bodyFont, new Rect(0.085f, 0.364f, 0.83f, 0.036f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            TMP_Text descText = CreateText(visual, "Text_Description", bodyFont, new Rect(0.085f, 0.135f, 0.83f, 0.21f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
            TMP_Text numberText = CreateText(visual, "Text_Number", titleFont, new Rect(0.50f, 0.058f, 0.415f, 0.045f), TextAlignmentOptions.MidlineRight, FontStyles.Normal);
            // 크기 단위: TextMeshPro(3D) 글자 크기 1 = 글자 칸(em) 10cm (TMP 소스: 크기 × 0.1). 0.04 = 4mm
            SetSize(nameText, 0.044f, 0.053f);   // 이름표(판 높이 6.8mm) 안에 들어가게, 긴 이름만 조금 줄어듦
            SetSize(descText, 0.034f, 0.040f);   // 4mm: 50장 설명이 모두 3줄 안 (글 폭 52mm ≈ 한 줄 13자)
            descText.lineSpacing = 10f;        // 줄 사이를 조금 띄워 3줄이 한 덩어리로 뭉치지 않게
            SetSize(infoText, 0.019f, 0.023f);
            SetSize(numberText, 0.020f, 0.025f);
            CardNamePlate plate = CreateNamePlate(visual, nameText);
            // 한 줄 글자: 줄바꿈하면 위로 넘쳐 그림 창을 덮으므로 끄고 자동 크기로만 맞춤
            infoText.textWrappingMode = TextWrappingModes.NoWrap;
            numberText.textWrappingMode = TextWrappingModes.NoWrap;

            // 속성 배지 아이콘 (원본: Assets/98. Doc/카드_속성아이콘_원본.html)
            var icons = AssetDatabase.LoadAssetAtPath<Texture2D>(ElementIconsPath);
            if (icons == null) Debug.LogWarning($"[CardPrefabBuilder] Element icons not found: {ElementIconsPath}");

            var view = root.AddComponent<CardView>();
            view.Configure(styles, mr, 0, nameText, icons, descText, infoText, numberText, plate);
            view.Bind(sample);
            return root;
        }

        static void SetSize(TMP_Text text, float min, float max)
        {
            text.fontSizeMin = min;
            text.fontSizeMax = max;
        }

        /// <summary>이름 뒤 등급별 이름표: 카드 면과 이름 글자 사이 높이에, 글자보다 먼저 그려지게</summary>
        static CardNamePlate CreateNamePlate(Transform visual, TMP_Text nameText)
        {
            var go = new GameObject("NamePlate");
            go.transform.SetParent(visual, false);
            go.transform.localPosition = new Vector3(0f, 0f, -Thickness / 2f - 0.00015f);
            var sr = go.AddComponent<SpriteRenderer>();
            // 빛을 받지 않는 기본 스프라이트 재질 (URP 3D에서도 그대로 보임)
            var mat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = 0;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            nameText.GetComponent<MeshRenderer>().sortingOrder = 1;

            var plate = visual.gameObject.AddComponent<CardNamePlate>();
            plate.Configure(sr, nameText);
            return plate;
        }

        static TMP_Text CreateText(Transform parent, string name, TMP_FontAsset font, Rect uvRect, TextAlignmentOptions align, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.fontStyle = style;
            text.alignment = align;
            text.enableAutoSizing = true;
            // TextMeshPro(3D) 글자 크기 1 = em 10cm. 자동 크기로 사각형 안에 맞춥니다.
            text.fontSizeMin = 0.05f;
            text.fontSizeMax = 0.5f;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.margin = Vector4.zero;
            text.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(uvRect.width * Width, uvRect.height * Height);
            rt.localPosition = new Vector3(
                (uvRect.center.x - 0.5f) * Width,
                (uvRect.center.y - 0.5f) * Height,
                -Thickness / 2f - 0.0003f);
            return text;
        }

        // ---------------------------------------------------------------- 배치 진입점 (미리보기는 CardPreviewRenderer)

        /// <summary>
        /// 배치 모드용: 프리팹을 만든 뒤 등급별 미리보기 이미지를 렌더링합니다.
        /// Unity.exe -batchmode -projectPath ... -executeMethod CardShop.Cards.EditorTools.CardPrefabBuilder.BuildFromCommandLine -cardPreviewOut <dir> -quit
        /// </summary>
        public static void BuildFromCommandLine()
        {
            Build();
            string outDir = GetArg("-cardPreviewOut");
            if (!string.IsNullOrEmpty(outDir)) CardPreviewRenderer.Render(outDir);
        }

        static string GetArg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
