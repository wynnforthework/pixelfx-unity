using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Serialization;

namespace PixelFx.Editor
{
    internal sealed class EffectLibraryWindow : EditorWindow
    {
        private enum LibraryFilter { All, BuiltIn, Variants, Originals }

        private static readonly string[] LibraryFilters = { "All", "Built-in", "Variants", "Originals" };
        private const float TileHeight = 95;
        private const float GridPadding = 6;
        private const float TileGap = 4;

        [Serializable]
        private sealed class EffectSnapshot
        {
            public string effectId;
            public string effectName;
            public string effectAssetPath;
            public string sourceScript;
            public string authoring;
            public string variantAssetPath;
            public PixelFxSettings draftSettings;
            public PreviewSnapshot preview;
        }

        [Serializable]
        private sealed class PreviewSnapshot
        {
            public string quality;
            public float timeSeconds;
            public float targetDistance;
            public bool secondaryTarget;
            public Vector3 effectPosition;
            public Vector3 effectRotation;
            public Vector3 effectScale;
            public bool includeTransformInVariant;
        }

        [SerializeField] private string selectedId = PixelFxLibrary.HeavyCleave;
        [SerializeField] private PixelFxVariant selectedVariant;
        [SerializeField] private LibraryFilter libraryFilter;
        [SerializeField] private string search = "";
        [SerializeField] private bool loop = true;
        [SerializeField] private PixelFxQuality quality;
        [SerializeField] private float targetDistance = 156.4f / 32;
        [SerializeField] private float arrowDistance = ArrowShotTimeline.Distance;
        [SerializeField] private float lanceDistance = IceLanceThrowTimeline.Distance;
        private float PreviewDistance => selectedId == PixelFxLibrary.IceLanceThrow ? lanceDistance
            : selectedId == PixelFxLibrary.ArrowShot ? arrowDistance : targetDistance;
        [SerializeField] private bool splash = true;
        [SerializeField] private GameObject previewActor;
        [SerializeField] private bool actorIsTarget;
        [SerializeField] private Vector3 previewEffectPosition;
        [SerializeField] private Vector3 previewEffectRotation;
        [SerializeField] private Vector3 previewEffectScaleAxes = Vector3.one;
        [SerializeField] private bool includeTransformInVariant;
        [SerializeField, HideInInspector, FormerlySerializedAs("previewEffectScale")]
        private float legacyPreviewEffectScale;
        [SerializeField] private PreviewCamera previewCamera = new PreviewCamera();
        private readonly EffectThumbnailCache thumbnails = new();
        private readonly List<EffectTile> matches = new();
        private string lastSearch;
        private LibraryFilter lastFilter;
        private bool resultsDirty = true;
        private string[] pendingVariants;
        private int variantCursor;
        private int revealIndex = -1;
        private int previousRow = -1;
        private double resumeThumbnails;
        private readonly List<PixelFxVariant> loadingVariants = new();
        private readonly List<PixelFxVariant> variants = new List<PixelFxVariant>();
        private PixelFxSettings draft;
        private EffectPreviewScene preview;
        private GameObject loadedActor;
        private bool refreshActor;
        private Vector2 gridScroll, settingsScroll;
        private float time;
        private bool playing;
        private double previous;

        [MenuItem("Tools/PixelFX/Effect Library")]
        private static void Open() => GetWindow<EffectLibraryWindow>("PixelFX Library");

        internal static void ShowOriginal(string id)
        {
            var window = GetWindow<EffectLibraryWindow>("PixelFX Library");
            window.libraryFilter = LibraryFilter.Originals;
            window.search = "";
            window.resultsDirty = true;
            window.Select(id, null);
            // The creator can run after an assembly reload, outside OnGUI.
            // Wait for a valid GUI skin before measuring the scrollbar.
            window.revealIndex = window.CollectMatches().FindIndex(entry => entry.Definition.Id == id);
            window.Focus();
        }

        private void OnEnable()
        {
            if (legacyPreviewEffectScale > 0)
            {
                previewEffectScaleAxes = Vector3.one * legacyPreviewEffectScale;
                legacyPreviewEffectScale = 0;
            }
            minSize = new Vector2(700, 420);
            wantsMouseMove = true;
            wantsMouseEnterLeaveWindow = true;
            BeginVariantScan();
            Select(selectedId, selectedVariant, keepBuiltinPreview: true);
            EditorApplication.update += Tick;
            EditorApplication.projectChanged += OnProjectChanged;
            ObjectChangeEvents.changesPublished += OnObjectsChanged;
            PrefabStage.prefabStageOpened += OnPrefabStageChanged;
            PrefabStage.prefabStageClosing += OnPrefabStageChanged;
            Undo.undoRedoPerformed += Reload;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.projectChanged -= OnProjectChanged;
            ObjectChangeEvents.changesPublished -= OnObjectsChanged;
            PrefabStage.prefabStageOpened -= OnPrefabStageChanged;
            PrefabStage.prefabStageClosing -= OnPrefabStageChanged;
            Undo.undoRedoPerformed -= Reload;
            preview?.Dispose();
            preview = null;
            loadedActor = null;
            thumbnails.Dispose();
            matches.Clear();
            variants.Clear();
            loadingVariants.Clear();
            pendingVariants = null;
        }

        private void BeginVariantScan()
        {
            pendingVariants = AssetDatabase.FindAssets("t:PixelFxVariant", new[] { "Assets" });
            loadingVariants.Clear();
            variantCursor = 0;
            if (matches.Count == 0) resultsDirty = true;
            thumbnails.ResetQueue();
            Repaint();
        }

        // Saving from this window needs the sorted index immediately. Other scans
        // publish the new list only when complete to keep scrolling stable.
        private void RefreshVariants()
        {
            BeginVariantScan();
            ReadVariants(double.PositiveInfinity);
        }

        private void ReadVariants(double deadline)
        {
            if (pendingVariants == null) return;
            while (variantCursor < pendingVariants.Length)
            {
                var path = AssetDatabase.GUIDToAssetPath(pendingVariants[variantCursor++]);
                var asset = AssetDatabase.LoadAssetAtPath<PixelFxVariant>(path);
                if (asset != null && !asset.UseLibraryDefaults && PixelFxLibrary.Contains(asset.EffectId))
                    loadingVariants.Add(asset);
                if (EditorApplication.timeSinceStartup >= deadline) return;
            }
            pendingVariants = null;
            variants.Clear();
            variants.AddRange(loadingVariants);
            loadingVariants.Clear();
            variants.RemoveAll(item => item == null);
            variants.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            if (libraryFilter == LibraryFilter.All || libraryFilter == LibraryFilter.Variants) resultsDirty = true;
            Repaint();
        }

        internal static string DefaultAssetPath(PixelFxDefinition effect) =>
            effect.IsOriginal ? PixelFxProjectPaths.Asset(effect.Id) :
            $"Packages/com.pixelfx.unity/Runtime/Effects/{effect.Id}/{effect.Id.Substring(effect.Id.LastIndexOf('/') + 1)}.asset";

        private string SelectedAssetPath(PixelFxDefinition effect) => selectedVariant == null
            ? DefaultAssetPath(effect)
            : AssetDatabase.GetAssetPath(selectedVariant);

        private void Reload()
        {
            BeginVariantScan();
            Select(selectedId, selectedVariant);
        }

        private void OnProjectChanged()
        {
            BeginVariantScan();
            refreshActor |= !ReferenceEquals(previewActor, null);
        }

        private void OnPrefabStageChanged(PrefabStage stage)
        {
            if (previewActor != null && stage.assetPath == AssetDatabase.GetAssetPath(previewActor))
                refreshActor = true;
        }

        private GameObject ActorSource()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (previewActor != null && stage != null && stage.assetPath == AssetDatabase.GetAssetPath(previewActor))
                return stage.prefabContentsRoot;
            return previewActor;
        }

        private void OnObjectsChanged(ref ObjectChangeEventStream changes)
        {
            if (previewActor == null || refreshActor) return;
            var source = ActorSource();
            for (int i = 0; i < changes.length; i++)
            {
                int instanceId;
                switch (changes.GetEventType(i))
                {
                    case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                        changes.GetChangeGameObjectOrComponentPropertiesEvent(i, out var properties);
                        instanceId = properties.instanceId;
                        break;
                    case ObjectChangeKind.ChangeAssetObjectProperties:
                        changes.GetChangeAssetObjectPropertiesEvent(i, out var asset);
                        instanceId = asset.instanceId;
                        break;
                    case ObjectChangeKind.ChangeGameObjectStructureHierarchy:
                        changes.GetChangeGameObjectStructureHierarchyEvent(i, out var hierarchy);
                        instanceId = hierarchy.instanceId;
                        break;
                    case ObjectChangeKind.ChangeGameObjectStructure:
                        changes.GetChangeGameObjectStructureEvent(i, out var structure);
                        instanceId = structure.instanceId;
                        break;
                    case ObjectChangeKind.CreateGameObjectHierarchy:
                        changes.GetCreateGameObjectHierarchyEvent(i, out var created);
                        instanceId = created.instanceId;
                        break;
                    case ObjectChangeKind.DestroyGameObjectHierarchy:
                        changes.GetDestroyGameObjectHierarchyEvent(i, out var destroyed);
                        instanceId = destroyed.parentInstanceId;
                        break;
                    case ObjectChangeKind.ChangeGameObjectParent:
                        changes.GetChangeGameObjectParentEvent(i, out var parent);
                        if (IsActorObject(parent.previousParentInstanceId, source))
                        {
                            refreshActor = true;
                            return;
                        }
                        instanceId = parent.instanceId;
                        break;
                    default:
                        continue;
                }
                if (!IsActorObject(instanceId, source)) continue;
                refreshActor = true;
                return;
            }
        }

        private bool IsActorObject(int instanceId, GameObject source)
        {
            var changed = EditorUtility.InstanceIDToObject(instanceId);
            var obj = changed is Component component ? component.gameObject : changed as GameObject;
            return obj != null && (obj.transform.IsChildOf(previewActor.transform)
                || (source != null && obj.transform.IsChildOf(source.transform)));
        }

        private void Select(string id, PixelFxVariant variant, bool keepBuiltinPreview = false)
        {
            if (!PixelFxLibrary.Contains(id) || (variant != null && variant.EffectId != id)) variant = null;
            string nextId = PixelFxLibrary.Contains(id) ? id : PixelFxLibrary.HeavyCleave;
            if (!keepBuiltinPreview || variant != null)
            {
                var placement = variant != null ? variant.Placement : null;
                ResetPreviewPlacement();
                includeTransformInVariant = placement.HasValue;
                if (placement is PixelFxPlacement saved)
                {
                    previewEffectPosition = saved.position;
                    previewEffectRotation = saved.rotation;
                    previewEffectScaleAxes = saved.scale;
                }
            }
            selectedId = nextId;
            selectedVariant = variant;
            var effect = PixelFxLibrary.Get(selectedId);
            var asset = variant != null ? variant : AssetDatabase.LoadAssetAtPath<PixelFxVariant>(DefaultAssetPath(effect));
            draft = asset != null ? asset.Settings : null;
            draft ??= effect.Defaults();
            time = 0;
            playing = false;
            Rebuild();
        }

        private void Rebuild()
        {
            preview ??= new EffectPreviewScene();
            var source = ActorSource();
            if (refreshActor || !ReferenceEquals(loadedActor, source))
            {
                refreshActor = false;
                preview.SetActor(source);
                loadedActor = source;
            }
            preview.SetPlacement(previewEffectPosition, previewEffectRotation, previewEffectScaleAxes);
            preview.SetEffect(selectedId, draft, PreviewDistance, splash, quality, actorIsTarget);
            time = Mathf.Clamp(time, 0, preview.Duration);
            Repaint();
        }

        private void Tick()
        {
            if (refreshActor) Rebuild();
            ReadVariants(EditorApplication.timeSinceStartup + 0.002);
            if (EditorApplication.timeSinceStartup >= resumeThumbnails && thumbnails.Process()) Repaint();
            double now = EditorApplication.timeSinceStartup;
            float dt = (float)(now - previous);
            previous = now;
            if (!playing || preview == null) return;
            time += Mathf.Min(dt, 0.1f);
            if (time >= preview.Duration)
            {
                if (loop) time %= preview.Duration;
                else { time = preview.Duration; playing = false; }
            }
            Repaint();
        }

        private void OnGUI()
        {
            if (preview == null) return;
            if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseLeaveWindow)
                Repaint();
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawGrid();
                using (new EditorGUILayout.VerticalScope())
                {
                    DrawPreview();
                    DrawParameters();
                }
            }
        }

        private float GridWidth => Mathf.Clamp(position.width * 0.37f, 245, 400);

        private static float GridScrollbarWidth => GUI.skin.verticalScrollbar.fixedWidth + GUI.skin.verticalScrollbar.margin.left;

        private float GridContentWidth => GridWidth - 2 * GridPadding - GridScrollbarWidth;

        private int GridColumns => Mathf.Max(2, Mathf.FloorToInt((GridContentWidth + TileGap) / 123));

        private void DrawGrid()
        {
            using (new EditorGUILayout.HorizontalScope(GUILayout.Width(GridWidth)))
            {
                GUILayout.Space(GridPadding);
                DrawGridContents();
                GUILayout.Space(GridPadding);
            }
        }

        private void DrawGridContents()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(GridWidth - 2 * GridPadding)))
            {
                GUILayout.Space(GridPadding);
                if (GUILayout.Button("+ New Effect")) PixelFxCreationWindow.Open();
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.BeginChangeCheck();
                    search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.ExpandWidth(true));
                    libraryFilter = (LibraryFilter)EditorGUILayout.Popup((int)libraryFilter, LibraryFilters,
                        EditorStyles.toolbarPopup, GUILayout.Width(88));
                    if (EditorGUI.EndChangeCheck()) gridScroll = Vector2.zero;
                    GUILayout.Space(GridScrollbarWidth);
                }
                GUILayout.Space(TileGap);
                var matches = CollectMatches();
                int columns = GridColumns;
                float width = GridContentWidth;
                float pitch = TileHeight + TileGap;
                var viewport = GUILayoutUtility.GetRect(GridWidth - 2 * GridPadding, 0, GUILayout.ExpandHeight(true));
                if (revealIndex >= 0 && Event.current.type != EventType.Layout)
                {
                    gridScroll = new Vector2(0, pitch * (revealIndex / columns));
                    revealIndex = -1;
                }
                int rowCount = (matches.Count + columns - 1) / columns;
                var content = new Rect(0, 0, width, rowCount * pitch);
                gridScroll = GUI.BeginScrollView(viewport, gridScroll, content, false, true);
                if (matches.Count == 0)
                {
                    string empty = libraryFilter == LibraryFilter.Variants ? "No matching variants" : "No matching effects";
                    GUI.Label(new Rect(0, 0, width, 24), pendingVariants == null ? empty : "Loading…",
                        EditorStyles.centeredGreyMiniLabel);
                }
                else
                {
                    float tileWidth = (width - (columns - 1) * TileGap) / columns;
                    int firstRow = Mathf.Max(0, Mathf.FloorToInt(gridScroll.y / pitch));
                    int endRow = Mathf.Min(rowCount, Mathf.CeilToInt((gridScroll.y + viewport.height) / pitch));
                    bool repaint = Event.current.type == EventType.Repaint;
                    if (repaint) BeginThumbnailFrame(firstRow);
                    for (int i = firstRow * columns; i < Mathf.Min(matches.Count, endRow * columns); i++)
                    {
                        var item = matches[i];
                        var tile = new Rect(i % columns * (tileWidth + TileGap), i / columns * pitch, tileWidth, TileHeight);
                        if (GUI.Button(tile, item.Button))
                            Select(item.Definition.Id, item.Variant);
                        if (repaint)
                        {
                            bool selected = selectedId == item.Definition.Id && selectedVariant == item.Variant;
                            DrawTileArtwork(tile, thumbnails.Request(item), item.Name, selected);
                        }
                    }
                    // Prefetch only after requesting all visible rows.
                    if (repaint)
                    {
                        if (firstRow > 0) PrefetchRow(firstRow - 1, columns);
                        if (endRow < rowCount) PrefetchRow(endRow, columns);
                    }
                }
                GUI.EndScrollView();
                GUILayout.Space(GridPadding);
            }
        }

        private void BeginThumbnailFrame(int firstRow)
        {
            // Individual simulations cannot be interrupted midway. Let fast
            // scrolling settle before starting another one.
            if (previousRow >= 0 && firstRow != previousRow)
                resumeThumbnails = EditorApplication.timeSinceStartup + 0.08;
            previousRow = firstRow;
            thumbnails.ResetQueue();
        }

        private void PrefetchRow(int row, int columns)
        {
            int end = Mathf.Min(matches.Count, (row + 1) * columns);
            for (int i = row * columns; i < end; i++) thumbnails.Request(matches[i]);
        }

        private static void DrawTileArtwork(Rect tile, Texture2D thumbnail, string name, bool selected)
        {
            bool dark = EditorGUIUtility.isProSkin;
            if (!selected && tile.Contains(Event.current.mousePosition) && EditorWindow.mouseOverWindow is EffectLibraryWindow)
                EditorGUI.DrawRect(new Rect(tile.x + 2, tile.y + 2, tile.width - 4, tile.height - 4),
                    new Color(1, 1, 1, dark ? 0.06f : 0.18f));

            Rect image = new Rect(tile.x + 3, tile.y + 3, tile.width - 6, 67);
            if (thumbnail != null) GUI.DrawTexture(image, thumbnail, ScaleMode.ScaleToFit);
            var label = new Rect(tile.x + 6, tile.y + 72, tile.width - 12, 18);
            if (selected)
            {
                var labelFill = dark ? new Color32(49, 74, 101, 255) : new Color32(197, 222, 249, 255);
                EditorGUI.DrawRect(new Rect(tile.x + 2, label.y - 1, tile.width - 4, label.height + 3), labelFill);
                var border = dark ? new Color32(101, 175, 247, 255) : new Color32(40, 103, 166, 255);
                const float thickness = 2;
                EditorGUI.DrawRect(new Rect(tile.x, tile.y, tile.width, thickness), border);
                EditorGUI.DrawRect(new Rect(tile.x, tile.yMax - thickness, tile.width, thickness), border);
                EditorGUI.DrawRect(new Rect(tile.x, tile.y + thickness, thickness, tile.height - 2 * thickness), border);
                EditorGUI.DrawRect(new Rect(tile.xMax - thickness, tile.y + thickness, thickness, tile.height - 2 * thickness), border);
            }
            GUI.Label(label, name, EditorStyles.miniLabel);
        }

        private List<EffectTile> CollectMatches()
        {
            if (!resultsDirty && lastSearch == search && lastFilter == libraryFilter) return matches;
            lastSearch = search;
            lastFilter = libraryFilter;
            resultsDirty = false;
            matches.Clear();
            thumbnails.ResetQueue();
            if (libraryFilter != LibraryFilter.Variants)
            {
                foreach (var effect in PixelFxLibrary.Effects)
                {
                    bool original = effect.IsOriginal;
                    if ((libraryFilter == LibraryFilter.All || original == (libraryFilter == LibraryFilter.Originals))
                        && Matches(effect, effect.Name))
                        matches.Add(new EffectTile(effect, null));
                }
            }
            if (libraryFilter == LibraryFilter.All || libraryFilter == LibraryFilter.Variants)
            {
                foreach (var variant in variants)
                {
                    if (variant == null || !PixelFxLibrary.Contains(variant.EffectId)) continue;
                    var effect = PixelFxLibrary.Get(variant.EffectId);
                    if (Matches(effect, variant.name)) matches.Add(new EffectTile(effect, variant));
                }
            }
            return matches;
        }

        private bool Matches(PixelFxDefinition effect, string name) =>
            string.IsNullOrEmpty(search) || (effect.Name + " " + effect.Id + " " + effect.Category + " " + name)
                .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        private void DrawPreview()
        {
            DrawPreviewControls();
            Rect rect = GUILayoutUtility.GetRect(300, 80, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            HandlePreviewInput(rect);
            if (Event.current.type == EventType.Repaint) preview.Draw(rect, time, previewCamera);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(new GUIContent(playing ? "Ⅱ" : "▶", "Play / Pause"), EditorStyles.toolbarButton, GUILayout.Width(32)))
                {
                    if (time >= preview.Duration) time = 0;
                    playing = !playing;
                }
                if (GUILayout.Button(new GUIContent("◀", "Previous frame"), EditorStyles.toolbarButton, GUILayout.Width(28))) Step(-1);
                if (GUILayout.Button(new GUIContent("▶|", "Next frame"), EditorStyles.toolbarButton, GUILayout.Width(28))) Step(1);
                loop = GUILayout.Toggle(loop, "Loop", EditorStyles.toolbarButton, GUILayout.Width(48));
                if (GUILayout.Button(new GUIContent("Copy for AI", "Copy the selected effect, draft settings and preview state"),
                    EditorStyles.toolbarButton, GUILayout.Width(85)))
                    CopyForAi();
                if (GUILayout.Button(new GUIContent("Ping Asset", "Locate the selected effect asset in the Project window"),
                    EditorStyles.toolbarButton, GUILayout.Width(72)))
                    PingAsset();
                GUILayout.FlexibleSpace();
                GUILayout.Label($"{time:F2} / {preview.Duration:F2} s", EditorStyles.miniLabel);
            }
            EditorGUI.BeginChangeCheck();
            float next = EditorGUILayout.Slider(time, 0, preview.Duration);
            if (EditorGUI.EndChangeCheck()) { playing = false; time = next; }
        }

        private void DrawPreviewControls()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Actor", EditorStyles.miniLabel, GUILayout.Width(33));
                var actor = (GameObject)EditorGUILayout.ObjectField(previewActor, typeof(GameObject), true);
                if (actor != previewActor)
                {
                    previewActor = actor;
                    Rebuild();
                    FramePreview();
                }
                if (previewActor != null && (selectedId == PixelFxLibrary.FireballThrow ||
                    selectedId == PixelFxLibrary.ArrowShot || selectedId == PixelFxLibrary.IceLanceThrow ||
                    selectedId == PixelFxLibrary.DashStrike || selectedId == PixelFxLibrary.PistolShots ||
                    selectedId == PixelFxLibrary.GroundPound || selectedId == PixelFxLibrary.SwordCombo ||
                    PixelFxLibrary.Get(selectedId).TargetFootX != 0))
                {
                    int role = EditorGUILayout.Popup(actorIsTarget ? 1 : 0, ActorRoles, EditorStyles.toolbarPopup, GUILayout.Width(62));
                    if ((role == 1) != actorIsTarget)
                    {
                        actorIsTarget = role == 1;
                        Rebuild();
                    }
                }
                previewCamera.Perspective = GUILayout.Toggle(previewCamera.Perspective,
                    new GUIContent(previewCamera.Perspective ? "Persp" : "Ortho", "Switch between perspective and orthographic projection"),
                    EditorStyles.toolbarButton, GUILayout.Width(46));
                if (GUILayout.Button(new GUIContent("Front", "Reset camera rotation"), EditorStyles.toolbarButton, GUILayout.Width(42)))
                    previewCamera.Front();
                if (GUILayout.Button(new GUIContent("Frame", "Center and fit the actor and effect"), EditorStyles.toolbarButton, GUILayout.Width(48)))
                    FramePreview();
            }
            if (previewActor != null && !preview.HasActorRenderer)
                EditorGUILayout.HelpBox("The selected object needs an active sprite or mesh renderer.", MessageType.Info);
        }

        private static readonly string[] ActorRoles = { "Caster", "Target" };

        private void HandlePreviewInput(Rect rect)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, rect);
            var input = Event.current;
            bool inside = rect.Contains(input.mousePosition);
            switch (input.GetTypeForControl(control))
            {
                case EventType.MouseDown when inside && input.button <= 2:
                    GUIUtility.hotControl = control;
                    input.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == control:
                    if (input.button == 1 || (input.button == 0 && input.alt))
                        previewCamera.Orbit(input.delta);
                    else previewCamera.Pan(input.delta, rect.height);
                    input.Use();
                    Repaint();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == control:
                    GUIUtility.hotControl = 0;
                    input.Use();
                    break;
                case EventType.ScrollWheel when inside:
                    previewCamera.Zoom(input.delta.y, (input.mousePosition - rect.center) / rect.height);
                    input.Use();
                    Repaint();
                    break;
                case EventType.KeyDown when inside && input.keyCode == KeyCode.F && !EditorGUIUtility.editingTextField:
                    FramePreview();
                    input.Use();
                    Repaint();
                    break;
            }
        }

        private void CopyForAi()
        {
            var effect = PixelFxLibrary.Get(selectedId);
            var snapshot = new EffectSnapshot
            {
                effectId = selectedId,
                effectName = effect.Name,
                effectAssetPath = DefaultAssetPath(effect),
                sourceScript = effect.IsOriginal ? PixelFxProjectPaths.Script(effect.Id) : "",
                authoring = effect.IsOriginal
                    ? "Edit only this project original's C# folder. Preserve the effect ID, runtime registration and parameter keys. Use deterministic sampling, Full and Simplified, and test the preview."
                    : "Use a saved variant for parameter changes. Create a project original for new behavior. Keep the installed package intact.",
                variantAssetPath = selectedVariant == null ? "" : AssetDatabase.GetAssetPath(selectedVariant),
                draftSettings = draft,
                preview = new PreviewSnapshot
                {
                    quality = quality.ToString(),
                    timeSeconds = time,
                    targetDistance = PreviewDistance,
                    secondaryTarget = splash,
                    effectPosition = previewEffectPosition,
                    effectRotation = previewEffectRotation,
                    effectScale = previewEffectScaleAxes,
                    includeTransformInVariant = includeTransformInVariant,
                },
            };
            EditorGUIUtility.systemCopyBuffer = JsonUtility.ToJson(snapshot, true);
            ShowNotification(new GUIContent("Copied for AI"));
        }

        private void PingAsset()
        {
            string path = SelectedAssetPath(PixelFxLibrary.Get(selectedId));
            var asset = AssetDatabase.LoadAssetAtPath<PixelFxVariant>(path);
            if (asset != null)
            {
                EditorUtility.FocusProjectWindow();
                EditorGUIUtility.PingObject(asset);
            }
            else ShowNotification(new GUIContent("Effect asset not found"));
        }

        private void Step(int direction)
        {
            playing = false;
            time = Mathf.Clamp(time + direction / (30 * preview.PlaybackSpeed), 0, preview.Duration);
        }

        private void DrawParameters()
        {
            var effect = PixelFxLibrary.Get(selectedId);
            var defaults = effect.Defaults();
            if (draft.palette == null || draft.palette.Length != defaults.palette.Length) draft.palette = defaults.palette;
            if (defaults.sparkPalette != null && draft.sparkPalette?.Length != defaults.sparkPalette.Length)
                draft.sparkPalette = defaults.sparkPalette;
            if (defaults.impactPalette != null && draft.impactPalette?.Length != defaults.impactPalette.Length)
                draft.impactPalette = defaults.impactPalette;
            if (defaults.glowPalette != null && draft.glowPalette?.Length != defaults.glowPalette.Length)
                draft.glowPalette = defaults.glowPalette;
            if (defaults.cloudPalette != null && draft.cloudPalette?.Length != defaults.cloudPalette.Length)
                draft.cloudPalette = defaults.cloudPalette;
            if (defaults.rainPalette != null && draft.rainPalette?.Length != defaults.rainPalette.Length)
                draft.rainPalette = defaults.rainPalette;
            if (defaults.copperPalette != null && draft.copperPalette?.Length != defaults.copperPalette.Length)
                draft.copperPalette = defaults.copperPalette;
            if (defaults.steelPalette != null && draft.steelPalette?.Length != defaults.steelPalette.Length)
                draft.steelPalette = defaults.steelPalette;
            if (defaults.paintPalette != null && draft.paintPalette?.Length != defaults.paintPalette.Length)
                draft.paintPalette = defaults.paintPalette;
            if (defaults.stonePalette != null && draft.stonePalette?.Length != defaults.stonePalette.Length)
                draft.stonePalette = defaults.stonePalette;
            if (defaults.woodPalette != null && draft.woodPalette?.Length != defaults.woodPalette.Length)
                draft.woodPalette = defaults.woodPalette;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(selectedVariant == null ? effect.Name : selectedVariant.name, EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Defaults", GUILayout.Width(66))) { draft = defaults; Rebuild(); }
                using (new EditorGUI.DisabledScope(selectedVariant == null || !AssetDatabase.GetAssetPath(selectedVariant).StartsWith("Assets/", StringComparison.Ordinal)))
                    if (GUILayout.Button("Update Variant", GUILayout.Width(108))) SaveVariant(true);
                if (GUILayout.Button("Save As Variant", GUILayout.Width(110))) SaveVariant(false);
            }
            settingsScroll = EditorGUILayout.BeginScrollView(settingsScroll, GUILayout.ExpandHeight(false));
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 125;
            EditorGUI.BeginChangeCheck();
            draft.seed = EditorGUILayout.IntField("Seed", draft.seed);
            draft.scale = EditorGUILayout.Slider("Scale", draft.scale, 0.15f, 4);
            draft.playbackSpeed = EditorGUILayout.Slider("Playback Speed", draft.playbackSpeed, 0.1f, 4);
            if (selectedId != PixelFxLibrary.ImpactFrame)
                draft.glow = EditorGUILayout.Slider("Glow", draft.glow, 0, 2);
            quality = (PixelFxQuality)EditorGUILayout.EnumPopup("Preview Quality", quality);
            bool combo = selectedId == PixelFxLibrary.SwordCombo;
            bool arrow = selectedId == PixelFxLibrary.Arrow || selectedId == PixelFxLibrary.ArrowShot;
            if (selectedId.StartsWith("transitions/", StringComparison.Ordinal))
                draft.coverColor = EditorGUILayout.ColorField(new GUIContent("Cover Color"), draft.coverColor, true, false, false);
            if (selectedId == PixelFxLibrary.Iris || selectedId == PixelFxLibrary.StarIris)
            {
                draft.focus.x = EditorGUILayout.Slider("Focus X", draft.focus.x, 0, ScreenTransition.Width);
                draft.focus.y = EditorGUILayout.Slider("Focus Y", draft.focus.y, 0, ScreenTransition.Height);
            }
            if (selectedId == PixelFxLibrary.ChestOpen)
            {
                DrawPalette("Gold", draft.palette, 0, 8);
                DrawPalette("Wood", draft.palette, 8, 15);
            }
            else if (selectedId == PixelFxLibrary.VineWhip)
            {
                DrawPalette("Vine", draft.palette, 0, 8);
                DrawPalette("Thorns", draft.palette, 8, 12);
                DrawPalette("Soil", draft.palette, 12, 20);
            }
            else if (selectedId == PixelFxLibrary.ToxicPuddle)
            {
                DrawPalette("Tar and light", draft.palette, 0, 8);
                DrawPalette("Sheen", draft.palette, 8, 12);
            }
            else if (selectedId == PixelFxLibrary.Tornado)
            {
                DrawPalette("Wind", draft.palette, 0, 8);
                DrawPalette("Dust", draft.palette, 8, 13);
                DrawPalette("Autumn leaves", draft.palette, 13, 17);
                DrawPalette("Green leaves", draft.palette, 17, 21);
            }
            else if (selectedId == PixelFxLibrary.Thorns)
            {
                DrawPalette("Thorns", draft.palette, 0, 8);
                DrawPalette("Leaves and light", draft.palette, 8, 12);
                DrawPalette("Soil", draft.palette, 12, 20);
            }
            else if (selectedId == PixelFxLibrary.SporeBurst)
            {
                DrawPalette("Spores", draft.palette, 0, 8);
                DrawPalette("Cap", draft.palette, 8, 14);
                DrawPalette("Stem", draft.palette, 14, 19);
            }
            else if (selectedId == PixelFxLibrary.RootSnare)
            {
                DrawPalette("Roots", draft.palette, 0, 8);
                DrawPalette("Leaves and light", draft.palette, 8, 12);
            }
            else if (selectedId == PixelFxLibrary.Quake)
            {
                DrawPalette("Stone", draft.palette, 0, 8);
                DrawPalette("Rift glow", draft.palette, 8, 13);
            }
            else if (selectedId == PixelFxLibrary.LeafStorm)
            {
                DrawPalette("Wind", draft.palette, 0, 6);
                DrawPalette("Green leaves", draft.palette, 6, 10);
                DrawPalette("Gold leaves", draft.palette, 10, 14);
                DrawPalette("Red leaves", draft.palette, 14, 18);
            }
            else if (selectedId == PixelFxLibrary.HealingBloom)
            {
                DrawPalette("Stem and light", draft.palette, 0, 8);
                DrawPalette("Petals", draft.palette, 8, 12);
                DrawPalette("Heart", draft.palette, 12, 16);
            }
            else if (selectedId == PixelFxLibrary.Boulder)
            {
                DrawPalette("Stone", draft.palette, 0, 8);
                DrawPalette("Sparks", draft.palette, 8, 12);
            }
            else if (selectedId == PixelFxLibrary.Snake)
            {
                DrawPalette("Scales", draft.palette, 0, 7);
                DrawPalette("Belly", draft.palette, 7, 10);
            }
            else if (selectedId == PixelFxLibrary.Jellyfish)
            {
                DrawPalette("Bell", draft.palette, 0, 8);
                DrawPalette("Glow Colors", draft.palette, 8, 12);
            }
            else if (selectedId == PixelFxLibrary.Frog)
            {
                DrawPalette("Skin", draft.palette, 0, 7);
                DrawPalette("Belly", draft.palette, 7, 10);
            }
            else if (selectedId == PixelFxLibrary.FlyingSkull)
            {
                DrawPalette("Fire", draft.palette, 0, 9);
                DrawPalette("Bone", draft.palette, 9, 16);
            }
            else if (selectedId == PixelFxLibrary.FishSchool)
            {
                DrawPalette("Body", draft.palette, 0, 7);
                DrawPalette("Stripe", draft.palette, 7, 10);
            }
            else if (selectedId == PixelFxLibrary.Eyeball)
            {
                DrawPalette("Eye", draft.palette, 0, 6);
                DrawPalette("Flesh", draft.palette, 6, 11);
                DrawPalette("Iris", draft.palette, 11, 16);
            }
            else if (selectedId == PixelFxLibrary.Butterfly)
            {
                DrawPalette("Wings", draft.palette, 0, 7);
                DrawPalette("Spots", draft.palette, 7, 11);
            }
            else if (selectedId == PixelFxLibrary.Bird)
            {
                DrawPalette("Plumage", draft.palette, 0, 7);
                DrawPalette("Breast", draft.palette, 7, 11);
            }
            else if (selectedId == PixelFxLibrary.Bat)
            {
                DrawPalette("Body", draft.palette, 0, 7);
                DrawPalette("Eyes", draft.palette, 7, 11);
            }
            else if (selectedId == PixelFxLibrary.Storm)
            {
                DrawPalette("Storm", draft.palette, 0, 8);
                DrawPalette("Lightning", draft.palette, 8, 14);
            }
            else if (selectedId == PixelFxLibrary.ShootingStars)
            {
                DrawPalette("Meteors", draft.palette, 0, 6);
                DrawPalette("Night Sky", draft.palette, 6, 11);
            }
            else if (selectedId == PixelFxLibrary.Fireflies)
            {
                DrawPalette("Lanterns", draft.palette, 0, 6);
                DrawPalette("Grass", draft.palette, 6, 12);
            }
            else if (selectedId == PixelFxLibrary.FallingLeaves)
            {
                DrawPalette("Autumn", draft.palette, 0, 6);
                DrawPalette("Reds", draft.palette, 6, 12);
                DrawPalette("Golds", draft.palette, 12, 18);
            }
            else if (selectedId == PixelFxLibrary.Aurora)
            {
                DrawPalette("Lower Curtain", draft.palette, 0, 7);
                DrawPalette("Upper Rays", draft.palette, 7, 14);
            }
            else if (selectedId == PixelFxLibrary.QuestComplete)
            {
                DrawPalette("Gold", draft.palette, 0, 8);
                DrawPalette("Ribbon", draft.palette, 8, 15);
            }
            else if (selectedId == PixelFxLibrary.Countdown)
            {
                DrawPalette("Digits", draft.palette, 0, 8);
                DrawPalette("Start Word", draft.palette, 8, 16);
            }
            else if (selectedId == PixelFxLibrary.Achievement)
            {
                DrawPalette("Medal Palette", draft.palette, 0, 8);
                DrawPalette("Ribbon Palette", draft.palette, 8, 13);
            }
            else if (selectedId == PixelFxLibrary.SlashWipe)
            {
                DrawPalette("Blade Palette", draft.palette, 0, 8);
                DrawPalette("Spark Palette", draft.palette, 8, 12);
            }
            else if (selectedId == PixelFxLibrary.GlitchWipe)
            {
                DrawPalette("Signal Palette", draft.palette, 0, 8);
                DrawPalette("Split Color", draft.palette, 8, 9);
            }
            else if (selectedId == PixelFxLibrary.Stunned)
            {
                DrawPalette("Star Palette", draft.palette, 0, 7);
                DrawPalette("Bird Palette", draft.palette, 7, 11);
                DrawPalette("Beak Color", draft.palette, 11, 12);
            }
            else if (selectedId == PixelFxLibrary.Rage)
            {
                DrawPalette("Rage Palette", draft.palette, 0, 8);
                DrawPalette("Heat Palette", draft.palette, 8, 12);
                DrawPalette("Steam Color", draft.palette, 12, 13);
            }
            else if (selectedId == PixelFxLibrary.Poisoned)
            {
                DrawPalette("Poison Palette", draft.palette, 0, 8);
                DrawPalette("Vein Color", draft.palette, 8, 9);
            }
            else if (selectedId == PixelFxLibrary.Haste)
            {
                DrawPalette("Speed Palette", draft.palette, 0, 7);
                DrawPalette("Dust Color", draft.palette, 7, 8);
            }
            else if (selectedId == PixelFxLibrary.Confused)
            {
                DrawPalette("Spiral Palette", draft.palette, 0, 6);
                DrawPalette("Marks Palette", draft.palette, 6, 10);
            }
            else if (selectedId == PixelFxLibrary.Burning)
            {
                DrawPalette("Fire Palette", draft.palette, 0, 9);
                DrawPalette("Char Palette", draft.palette, 9, 12);
                DrawPalette("Smoke Color", draft.palette, 12, 13);
            }
            else if (selectedId == PixelFxLibrary.SummonRise)
            {
                DrawPalette("Rune Palette", draft.palette, 0, SummonRiseEffect.Body);
                DrawPalette("Body Palette", draft.palette, SummonRiseEffect.Body, SummonRiseEffect.Horn);
                DrawPalette("Horn Palette", draft.palette, SummonRiseEffect.Horn, SummonRiseEffect.Stone);
                DrawPalette("Stone Palette", draft.palette, SummonRiseEffect.Stone);
            }
            else DrawPalette(combo ? "Sword Slash Palette" : arrow ? "Fletching Palette" : "Palette", draft.palette);
            if (arrow)
            {
                DrawPalette("Wood Palette", draft.woodPalette);
                draft.wind = EditorGUILayout.ColorField(new GUIContent("Wind Color"), draft.wind, true, false, false);
            }
            if (combo) DrawPalette("Double Slash Palette", draft.glowPalette);
            if (defaults.sparkPalette != null)
                DrawPalette(selectedId == PixelFxLibrary.Hologram ? "Split Color" :
                    selectedId == PixelFxLibrary.Poof ? "Star Palette" : "Spark Palette", draft.sparkPalette);
            if (defaults.impactPalette != null) DrawPalette(combo ? "Heavy Cleave Palette" : "Impact Palette", draft.impactPalette);
            if (!combo && defaults.glowPalette != null)
                DrawPalette(selectedId == PixelFxLibrary.Eclipse ? "Pearl Palette" :
                    selectedId == PixelFxLibrary.SoulDrain ? "Soul Palette" :
                    selectedId == PixelFxLibrary.Disintegrate ? "Accent Palette" :
                    selectedId == PixelFxLibrary.IceLanceThrow ? "Charge Palette" : "Glow Palette", draft.glowPalette);
            if (defaults.cloudPalette != null)
                DrawPalette(selectedId == PixelFxLibrary.StormCloud ? "Cloud Palette" : "Smoke Palette", draft.cloudPalette);
            if (defaults.rainPalette != null) DrawPalette("Rain Palette", draft.rainPalette);
            if (defaults.copperPalette != null)
            {
                string label = selectedId == PixelFxLibrary.PistolShot || selectedId == PixelFxLibrary.SmgBurst
                    ? "Brass Palette" :
                    selectedId == PixelFxLibrary.ShotgunBlast ? "Shell Palette" : "Copper Palette";
                DrawPalette(label, draft.copperPalette);
            }
            if (defaults.steelPalette != null)
                DrawPalette(selectedId == PixelFxLibrary.TractorBeam ? "Hull Palette" :
                    selectedId == PixelFxLibrary.CannonShot ? "Iron Palette" : "Steel Palette", draft.steelPalette);
            if (defaults.paintPalette != null) DrawPalette("Paint Palette", draft.paintPalette);
            if (defaults.stonePalette != null)
                DrawPalette(selectedId == PixelFxLibrary.Curse || selectedId == PixelFxLibrary.NecroSkulls
                    ? "Bone Palette" : selectedId == PixelFxLibrary.DissolveBurn ? "Ash Palette" : "Stone Palette", draft.stonePalette);
            switch (selectedId)
            {
                case PixelFxLibrary.SmgBurst:
                    draft.height = EditorGUILayout.Slider("Muzzle Height (px)", draft.height,
                        SmgBurstEffect.MinHeight, SmgBurstEffect.MaxHeight);
                    break;
                case PixelFxLibrary.ShotgunBlast:
                    draft.height = EditorGUILayout.Slider("Muzzle Height (px)", draft.height,
                        ShotgunBlastEffect.MinHeight, ShotgunBlastEffect.MaxHeight);
                    break;
                case PixelFxLibrary.PistolShot:
                    draft.height = EditorGUILayout.Slider("Muzzle Height (px)", draft.height,
                        PistolShotEffect.MinHeight, PistolShotEffect.MaxHeight);
                    break;
                case PixelFxLibrary.MagicMissile:
                    draft.height = EditorGUILayout.Slider("Launch Height (px)", draft.height,
                        MagicMissileEffect.MinHeight, MagicMissileEffect.MaxHeight);
                    draft.reach = EditorGUILayout.Slider("Reach (px)", draft.reach,
                        MagicMissileEffect.MinReach, MagicMissileEffect.MaxReach);
                    break;
                case PixelFxLibrary.Jetpack:
                    draft.jetLength = EditorGUILayout.IntSlider("Flame Length (px)", draft.jetLength,
                        JetpackEffect.MinLength, JetpackEffect.MaxLength);
                    break;
                case PixelFxLibrary.ForceField:
                    draft.fieldRadius = EditorGUILayout.IntSlider("Radius (px)", draft.fieldRadius,
                        ForceFieldEffect.MinRadius, ForceFieldEffect.MaxRadius);
                    break;
                case PixelFxLibrary.EmpBlast:
                    draft.empRadius = EditorGUILayout.Slider("Radius (px)", draft.empRadius, EmpBlastEffect.MinRadius, EmpBlastEffect.MaxRadius);
                    draft.fringe = EditorGUILayout.ColorField(new GUIContent("Fringe Color"), draft.fringe, true, false, false);
                    break;
                case PixelFxLibrary.WarpIn:
                case PixelFxLibrary.RespawnBeam:
                    draft.warpWidth = EditorGUILayout.Slider("Beam Half Width", draft.warpWidth,
                        WarpInEffect.MinWidth, WarpInEffect.MaxWidth);
                    break;
                case PixelFxLibrary.Rocket:
                    draft.rocketSpeed = EditorGUILayout.Slider(
                        new GUIContent("Wake Speed", "Backward drift of smoke and sparks in pixels per second at Full quality."),
                        draft.rocketSpeed, RocketEffect.MinSpeed, RocketEffect.MaxSpeed);
                    break;
                case PixelFxLibrary.PlasmaShot:
                    draft.plasmaSize = EditorGUILayout.Slider("Core Size (px)", draft.plasmaSize,
                        PlasmaShotEffect.MinSize, PlasmaShotEffect.MaxSize);
                    draft.plasmaSpeed = EditorGUILayout.Slider(
                        new GUIContent("Spark Speed", "Backward spark drift in pixels per second at Full quality."),
                        draft.plasmaSpeed, PlasmaShotEffect.MinSpeed, PlasmaShotEffect.MaxSpeed);
                    break;
                case PixelFxLibrary.LaserBolt:
                    draft.laserLength = EditorGUILayout.Slider("Beam Length (px)", draft.laserLength,
                        LaserBoltEffect.MinLength, LaserBoltEffect.MaxLength);
                    break;
                case PixelFxLibrary.EnergyDisc:
                    draft.discRadius = EditorGUILayout.Slider("Disc Radius (px)", draft.discRadius,
                        EnergyDiscEffect.MinRadius, EnergyDiscEffect.MaxRadius);
                    draft.discTeeth = EditorGUILayout.IntSlider("Teeth", draft.discTeeth,
                        EnergyDiscEffect.MinTeeth, EnergyDiscEffect.MaxTeeth);
                    draft.discSpeed = EditorGUILayout.Slider(new GUIContent("Spark Drift (px/s)",
                        "Speed input for the spark wake in Full quality. The game controls the disc's movement."),
                        draft.discSpeed, EnergyDiscEffect.MinSpeed, EnergyDiscEffect.MaxSpeed);
                    break;
                case PixelFxLibrary.SignalFlare:
                    draft.height = EditorGUILayout.Slider("Burst Height (px)", draft.height,
                        SignalFlareEffect.MinHeight, SignalFlareEffect.MaxHeight);
                    break;
                case PixelFxLibrary.CannonShot:
                    draft.height = EditorGUILayout.Slider("Muzzle Height (px)", draft.height,
                        CannonShotEffect.MinHeight, CannonShotEffect.MaxHeight);
                    break;
                case PixelFxLibrary.Disintegrate:
                    draft.windStrength = EditorGUILayout.Slider("Wind Strength", draft.windStrength, 0, DisintegrateEffect.MaxWind);
                    break;
                case PixelFxLibrary.EggHatch:
                    draft.speckle = EditorGUILayout.ColorField(new GUIContent("Speckle Color"), draft.speckle, true, false, false);
                    break;
                case PixelFxLibrary.CoinCollect:
                    draft.collectCount = EditorGUILayout.IntSlider("Coins", draft.collectCount, 1, CoinCollectEffect.MaxCoins);
                    draft.startCount = EditorGUILayout.IntField("Starting Count", draft.startCount);
                    break;
                case PixelFxLibrary.CoinDrop:
                    draft.coinCount = EditorGUILayout.IntSlider("Coins", draft.coinCount, 1, CoinDropEffect.MaxCount);
                    break;
                case PixelFxLibrary.BulletTracer:
                    draft.tracerLength = EditorGUILayout.Slider("Trail Length (px)", draft.tracerLength,
                        BulletTracerEffect.MinLength, BulletTracerEffect.MaxLength);
                    draft.tracerSpeed = EditorGUILayout.Slider(new GUIContent("Spark Speed", "Speed in pixels per second used for spark drift in Full quality."),
                        draft.tracerSpeed, BulletTracerEffect.MinSpeed, BulletTracerEffect.MaxSpeed);
                    break;
                case PixelFxLibrary.ImpactFrame:
                    draft.lines = EditorGUILayout.IntSlider("Burst Lines", draft.lines, 1, ImpactFrameEffect.MaxLines);
                    break;
                case PixelFxLibrary.PlasmaBall:
                    draft.tendrils = EditorGUILayout.IntSlider("Tendrils", draft.tendrils, 1, PlasmaBallEffect.MaxTendrils);
                    break;
                case PixelFxLibrary.SnowflakeBurst:
                    draft.flakeCount = EditorGUILayout.IntSlider("Snowflakes", draft.flakeCount, 1, SnowflakeBurstEffect.MaxCount);
                    break;
                case PixelFxLibrary.FrostBreath:
                    draft.frostSpread = EditorGUILayout.Slider("Spread (rad)", draft.frostSpread, FrostBreathEffect.MinSpread, FrostBreathEffect.MaxSpread);
                    draft.frostPower = EditorGUILayout.Slider("Puff Speed", draft.frostPower, FrostBreathEffect.MinPower, FrostBreathEffect.MaxPower);
                    break;
                case PixelFxLibrary.WhipCrack:
                    draft.whipLength = EditorGUILayout.Slider("Whip Length (px)", draft.whipLength, WhipCrackEffect.MinLength, WhipCrackEffect.MaxLength);
                    break;
                case PixelFxLibrary.Uppercut:
                    draft.outline = EditorGUILayout.ColorField(new GUIContent("Outline Color"), draft.outline, true, false, false);
                    break;
                case PixelFxLibrary.Thrust:
                    draft.reach = EditorGUILayout.Slider("Reach (px)", draft.reach, ThrustEffect.MinReach, ThrustEffect.MaxReach);
                    break;
                case PixelFxLibrary.DashStrike:
                case PixelFxLibrary.SwordSlash:
                    draft.radius = EditorGUILayout.Slider("Radius (px)", draft.radius, SwordSlashEffect.MinRadius, SwordSlashEffect.MaxRadius);
                    break;
                case PixelFxLibrary.SpinSlash:
                    draft.radius = EditorGUILayout.Slider("Radius (px)", draft.radius, SpinSlashEffect.MinRadius, SpinSlashEffect.MaxRadius);
                    break;
                case PixelFxLibrary.IceLance:
                    draft.lanceLength = EditorGUILayout.Slider("Lance Length (px)", draft.lanceLength, IceLanceEffect.MinLength, IceLanceEffect.MaxLength);
                    break;
                case PixelFxLibrary.BulletImpact:
                case PixelFxLibrary.Ricochet:
                case PixelFxLibrary.HeavyLanding:
                case PixelFxLibrary.HammerSmash:
                case PixelFxLibrary.SpearSweep:
                case PixelFxLibrary.HomingMissile:
                    if (selectedId == PixelFxLibrary.BulletImpact)
                        draft.height = EditorGUILayout.Slider("Impact Height (px)", draft.height, BulletImpactEffect.MinHeight, BulletImpactEffect.MaxHeight);
                    draft.stone = EditorGUILayout.ColorField(new GUIContent("Stone Color"), draft.stone, true, false, false);
                    break;
                case PixelFxLibrary.BlizzardVortex:
                    draft.height = EditorGUILayout.Slider("Vortex Height (px)", draft.height, BlizzardVortexEffect.MinHeight, BlizzardVortexEffect.MaxHeight);
                    break;
                case PixelFxLibrary.SpawnPortal:
                    draft.portalWidth = EditorGUILayout.Slider("Portal Half Width (px)", draft.portalWidth,
                        SpawnPortalEffect.MinWidth, SpawnPortalEffect.MaxWidth);
                    break;
                case PixelFxLibrary.SoulRise:
                    draft.height = EditorGUILayout.Slider("Rise Height (px)", draft.height, SoulRiseEffect.MinHeight, SoulRiseEffect.MaxHeight);
                    break;
                case PixelFxLibrary.IceCrystal:
                    draft.height = EditorGUILayout.Slider("Hover Height (px)", draft.height, IceCrystalEffect.MinHeight, IceCrystalEffect.MaxHeight);
                    break;
                case PixelFxLibrary.EarthStomp:
                case PixelFxLibrary.EarthSpike:
                    draft.height = EditorGUILayout.Slider("Spike Height (px)", draft.height, EarthStompEffect.MinHeight, EarthStompEffect.MaxHeight);
                    break;
                case PixelFxLibrary.IceSpikes:
                    draft.reach = EditorGUILayout.Slider("Reach (px)", draft.reach, IceSpikesEffect.MinReach, IceSpikesEffect.MaxReach);
                    draft.height = EditorGUILayout.Slider("Height (px)", draft.height, IceSpikesEffect.MinHeight, IceSpikesEffect.MaxHeight);
                    break;
                case PixelFxLibrary.Thunderclap:
                    draft.reach = EditorGUILayout.Slider("Reach (px)", draft.reach, ThunderclapEffect.MinReach, ThunderclapEffect.MaxReach);
                    break;
                case PixelFxLibrary.FrostNova:
                    draft.reach = EditorGUILayout.Slider("Reach (px)", draft.reach, FrostNovaEffect.MinReach, FrostNovaEffect.MaxReach);
                    break;
                case PixelFxLibrary.Countdown:
                    draft.countdownFrom = EditorGUILayout.IntSlider("From", draft.countdownFrom, 1, 3);
                    draft.text = EditorGUILayout.TextField("Start Word", draft.text ?? defaults.text);
                    break;
                case PixelFxLibrary.CritNumber:
                    draft.text = EditorGUILayout.TextField("Value", draft.text ?? defaults.text);
                    draft.label = EditorGUILayout.TextField("Tag", draft.label ?? defaults.label);
                    break;
                case PixelFxLibrary.DamageNumber:
                    draft.text = EditorGUILayout.TextField("Value", draft.text ?? defaults.text);
                    break;
                case PixelFxLibrary.HealthBarHit:
                    draft.healthFrom = EditorGUILayout.Slider("Initial Health", draft.healthFrom, 0, 1);
                    draft.healthTo = EditorGUILayout.Slider("Final Health", draft.healthTo, 0, draft.healthFrom);
                    break;
                case PixelFxLibrary.LevelUp:
                    draft.text = EditorGUILayout.TextField("Title", draft.text ?? defaults.text);
                    break;
                case PixelFxLibrary.QuestComplete:
                    draft.text = EditorGUILayout.TextField("Title", draft.text ?? defaults.text);
                    break;
                case PixelFxLibrary.Geyser:
                    draft.height = EditorGUILayout.Slider("Jet Height (px)", draft.height, GeyserEffect.MinHeight, GeyserEffect.MaxHeight);
                    break;
                case PixelFxLibrary.Splash:
                    draft.splashStone = EditorGUILayout.Toggle("Show Stone", draft.splashStone);
                    break;
                case PixelFxLibrary.WaterJet:
                    draft.waterJetLength = EditorGUILayout.Slider("Jet Length (px)", draft.waterJetLength,
                        WaterJetEffect.MinLength, WaterJetEffect.MaxLength);
                    break;
                case PixelFxLibrary.WaterOrb:
                    draft.waterOrbRadius = EditorGUILayout.Slider("Orb Radius (px)", draft.waterOrbRadius, WaterOrbEffect.MinRadius, WaterOrbEffect.MaxRadius);
                    break;
                case PixelFxLibrary.Portal:
                    draft.arcanePortalWidth = EditorGUILayout.Slider("Horizontal Radius (px)", draft.arcanePortalWidth,
                        PortalEffect.MinWidth, PortalEffect.MaxWidth);
                    draft.arcanePortalHeight = EditorGUILayout.Slider("Vertical Radius (px)", draft.arcanePortalHeight,
                        PortalEffect.MinHeight, PortalEffect.MaxHeight);
                    break;
                case PixelFxLibrary.Eyeball:
                    draft.eyeballHover = EditorGUILayout.Slider("Hover Height (px)", draft.eyeballHover,
                        EyeballEffect.MinHover, EyeballEffect.MaxHover);
                    break;
                case PixelFxLibrary.FlyingSkull:
                    draft.skullHover = EditorGUILayout.Slider("Hover (px)", draft.skullHover,
                        FlyingSkullEffect.MinHover, FlyingSkullEffect.MaxHover);
                    draft.skullFloor = EditorGUILayout.Toggle("Floor", draft.skullFloor);
                    break;
                case PixelFxLibrary.Ghost:
                    draft.ghostHover = EditorGUILayout.Slider("Hover (px)", draft.ghostHover,
                        GhostEffect.MinHover, GhostEffect.MaxHover);
                    break;
                case PixelFxLibrary.Slime:
                    draft.slimeHop = EditorGUILayout.Slider("Hop Height (px)", draft.slimeHop,
                        SlimeEffect.MinHop, SlimeEffect.MaxHop);
                    break;
                case PixelFxLibrary.Wisp:
                    draft.wispHover = EditorGUILayout.Slider("Hover (px)", draft.wispHover,
                        WispEffect.MinHover, WispEffect.MaxHover);
                    break;
                case PixelFxLibrary.Boulder:
                    draft.boulderRadius = EditorGUILayout.Slider("Radius (px)", draft.boulderRadius,
                        BoulderEffect.MinRadius, BoulderEffect.MaxRadius);
                    break;
                case PixelFxLibrary.PoisonCloud:
                    draft.poisonSpread = EditorGUILayout.Slider("Spread", draft.poisonSpread,
                        PoisonCloudEffect.MinSpread, PoisonCloudEffect.MaxSpread);
                    break;
                case PixelFxLibrary.Quake:
                    draft.reach = EditorGUILayout.Slider("Reach (px)", draft.reach,
                        QuakeEffect.MinReach, QuakeEffect.MaxReach);
                    break;
                case PixelFxLibrary.Thorns:
                    draft.thornCount = EditorGUILayout.IntSlider("Thorns", draft.thornCount,
                        ThornsEffect.MinCount, ThornsEffect.MaxCount);
                    break;
                case PixelFxLibrary.ChestOpen:
                    draft.chestCoins = EditorGUILayout.IntSlider("Coins", draft.chestCoins,
                        ChestOpenEffect.MinCount, ChestOpenEffect.MaxCount);
                    break;
                case PixelFxLibrary.Tornado:
                    draft.height = EditorGUILayout.Slider("Height (px)", draft.height,
                        TornadoEffect.MinHeight, TornadoEffect.MaxHeight);
                    break;
                case PixelFxLibrary.ToxicPuddle:
                    draft.puddleHalfWidth = EditorGUILayout.Slider("Half Width (px)", draft.puddleHalfWidth,
                        ToxicPuddleEffect.MinHalfWidth, ToxicPuddleEffect.MaxHalfWidth);
                    break;
                case PixelFxLibrary.Rain:
                    draft.rainDensity = EditorGUILayout.Slider("Rain Density", draft.rainDensity, 0, RainEffect.MaxDensity);
                    break;
                case PixelFxLibrary.Waterfall:
                    draft.waterfallHeight = EditorGUILayout.IntSlider("Fall Height (px)", draft.waterfallHeight,
                        WaterfallEffect.MinHeight, WaterfallEffect.MaxHeight);
                    draft.waterfallHalfWidth = EditorGUILayout.IntSlider("Half Width (px)", draft.waterfallHalfWidth,
                        WaterfallEffect.MinHalfWidth, WaterfallEffect.MaxHalfWidth);
                    draft.waterfallLedge = EditorGUILayout.Toggle("Show Ledge", draft.waterfallLedge);
                    break;
                case PixelFxLibrary.Drip:
                    draft.height = EditorGUILayout.Slider("Drop Height (px)", draft.height, DripEffect.MinHeight, DripEffect.MaxHeight);
                    draft.dripSource = EditorGUILayout.Toggle("Show Dripstone", draft.dripSource);
                    break;
                case PixelFxLibrary.ComboCounter:
                    draft.comboCount = EditorGUILayout.IntField("Combo Count", draft.comboCount);
                    draft.label = EditorGUILayout.TextField("Label", draft.label ?? defaults.label);
                    break;
                case PixelFxLibrary.Achievement:
                    draft.title = EditorGUILayout.TextField("Title", draft.title ?? defaults.title);
                    goto case PixelFxLibrary.CartoonPow;
                case PixelFxLibrary.CartoonPow:
                    draft.text = EditorGUILayout.TextField(new GUIContent("Text",
                        "Short words in the PixelFX font. Supports Latin letters, digits and selected punctuation."), draft.text ?? defaults.text);
                    break;
                case PixelFxLibrary.SwordCombo:
                    draft.radius = EditorGUILayout.Slider("First Slash Radius (px)", draft.radius, SwordSlashEffect.MinRadius, SwordSlashEffect.MaxRadius);
                    draft.bladeWidth = EditorGUILayout.Slider("Cleave Blade Width", draft.bladeWidth, 0.4f, 1.7f);
                    draft.sparks = EditorGUILayout.Slider("Cleave Spark Density", draft.sparks, 0, 2);
                    break;
                case PixelFxLibrary.HeavyCleave:
                    draft.bladeWidth = EditorGUILayout.Slider("Blade Width", draft.bladeWidth, 0.4f, 1.7f);
                    draft.sparks = EditorGUILayout.Slider("Spark Density", draft.sparks, 0, 2);
                    break;
                case PixelFxLibrary.ChargeUp:
                    draft.castDuration = EditorGUILayout.Slider("Charge Duration", draft.castDuration,
                        ChargeUpEffect.MinCharge, ChargeUpEffect.MaxCharge);
                    break;
                case PixelFxLibrary.IceLanceThrow:
                    draft.castDuration = EditorGUILayout.Slider("Cast Duration", draft.castDuration, 0, 4);
                    draft.flightSpeed = EditorGUILayout.Slider("Flight Speed", draft.flightSpeed, 0.25f, 40);
                    draft.lanceLength = EditorGUILayout.Slider("Lance Length (px)", draft.lanceLength, IceLanceEffect.MinLength, IceLanceEffect.MaxLength);
                    draft.flakeCount = EditorGUILayout.IntSlider("Snowflakes", draft.flakeCount, 1, SnowflakeBurstEffect.MaxCount);
                    lanceDistance = EditorGUILayout.Slider("Target Distance", lanceDistance, 0, 12);
                    splash = EditorGUILayout.Toggle("Secondary Target", splash);
                    break;
                case PixelFxLibrary.ArrowShot:
                    draft.castDuration = EditorGUILayout.Slider("Draw Duration", draft.castDuration, 0, 4);
                    draft.flightSpeed = EditorGUILayout.Slider("Flight Speed", draft.flightSpeed, 0.25f, 40);
                    arrowDistance = EditorGUILayout.Slider("Target Distance", arrowDistance, 0, 12);
                    splash = EditorGUILayout.Toggle("Secondary Target", splash);
                    break;
                case PixelFxLibrary.FireballThrow:
                    draft.castDuration = EditorGUILayout.Slider("Cast Duration", draft.castDuration, 0, 4);
                    draft.flightSpeed = EditorGUILayout.Slider("Flight Speed", draft.flightSpeed, 0.25f, 40);
                    draft.blastSize = EditorGUILayout.Slider("Blast Size", draft.blastSize, 0.3f, 2);
                    targetDistance = EditorGUILayout.Slider("Target Distance", targetDistance, 0, 12);
                    splash = EditorGUILayout.Toggle("Secondary Target", splash);
                    break;
            }
            foreach (var spec in effect.Parameters)
            {
                float value = draft.GetParameter(spec.Key);
                draft.SetParameter(spec.Key, spec.Integer
                    ? EditorGUILayout.IntSlider(spec.Label, (int)value, (int)spec.Min, (int)spec.Max)
                    : EditorGUILayout.Slider(spec.Label, value, spec.Min, spec.Max));
            }
            if (EditorGUI.EndChangeCheck()) Rebuild();
            DrawPreviewPlacement();
            EditorGUIUtility.labelWidth = originalLabelWidth;
            EditorGUILayout.EndScrollView();
        }

        private static void DrawPalette(string label, Color[] palette, int start = 0, int end = -1)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(label, GUILayout.Width(120));
                for (int i = start; i < (end < 0 ? palette.Length : end); i++)
                    palette[i] = EditorGUILayout.ColorField(GUIContent.none, palette[i], false, false, false, GUILayout.MaxWidth(42));
            }
        }

        private void DrawPreviewPlacement()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Preview Transform", EditorStyles.boldLabel);
                if (GUILayout.Button("Reset", GUILayout.Width(55)))
                {
                    ResetPreviewPlacement();
                    ApplyPreviewPlacement();
                }
            }
            EditorGUI.BeginChangeCheck();
            previewEffectPosition = EditorGUILayout.Vector3Field("Position", previewEffectPosition);
            previewEffectRotation = EditorGUILayout.Vector3Field("Rotation", previewEffectRotation);
            previewEffectScaleAxes = EditorGUILayout.Vector3Field("Scale", previewEffectScaleAxes);
            if (EditorGUI.EndChangeCheck()) ApplyPreviewPlacement();
            includeTransformInVariant = EditorGUILayout.ToggleLeft(
                new GUIContent("Include Transform in Variant", "Save Position, Rotation and Scale with the variant for runtime playback."),
                includeTransformInVariant);
        }

        private void ApplyPreviewPlacement()
        {
            preview.SetPlacement(previewEffectPosition, previewEffectRotation, previewEffectScaleAxes);
            Repaint();
        }

        private void ResetPreviewPlacement()
        {
            previewEffectPosition = Vector3.zero;
            previewEffectRotation = Vector3.zero;
            previewEffectScaleAxes = Vector3.one;
        }

        private void FramePreview()
        {
            preview.FramePlacement();
            previewCamera.Frame();
        }

        private void SaveVariant(bool update)
        {
            PixelFxPlacement? placement = includeTransformInVariant
                ? new PixelFxPlacement(previewEffectPosition, previewEffectRotation, previewEffectScaleAxes)
                : (PixelFxPlacement?)null;
            if (update)
            {
                Undo.RecordObject(selectedVariant, "Update PixelFX Variant");
                selectedVariant.Configure(selectedId, draft, placement);
                EditorUtility.SetDirty(selectedVariant);
            }
            else
            {
                if (!AssetDatabase.IsValidFolder(PixelFxProjectPaths.Variants))
                {
                    System.IO.Directory.CreateDirectory(PixelFxProjectPaths.Variants);
                    AssetDatabase.Refresh();
                }
                string path = EditorUtility.SaveFilePanelInProject("Save PixelFX Variant",
                    PixelFxLibrary.Get(selectedId).Name + " Variant", "asset", "", PixelFxProjectPaths.Variants);
                if (string.IsNullOrEmpty(path)) return;
                path = AssetDatabase.GenerateUniqueAssetPath(path);
                var variant = CreateInstance<PixelFxVariant>();
                variant.Configure(selectedId, draft, placement);
                AssetDatabase.CreateAsset(variant, path);
                selectedVariant = variant;
            }
            AssetDatabase.SaveAssets();
            RefreshVariants();
            if (!update)
            {
                libraryFilter = LibraryFilter.Variants;
                search = "";
                revealIndex = variants.IndexOf(selectedVariant);
            }
        }
    }
}
