// Assets/Editor/ContextExporterWindow.cs
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ShamanicArts.ContextExporter.Editor // Added namespace
{
    // Moved ExportMode enum here, directly under the namespace
    public enum ExportMode
    {
        FromCurrentSelection,
        ActiveSceneRoots,
        SpecificComponentOnly
    }

    public class ContextExporterWindow : EditorWindow
    {
        // ExportMode enum is now defined outside this class but within the same namespace
        private ExportMode _exportMode = ExportMode.FromCurrentSelection;
        private bool _includeInactiveGameObjects = false;
        private bool _includeDisabledComponents = false;
        private int _maxHierarchyDepth = 10;
        private Vector2 _scrollPositionObjects;
        private Vector2 _scrollPositionPreview;
        private string _previewData = "Generate data to see a preview.";

        private static List<Object> _initialTargetsFromContextMenu = new List<Object>();
        private List<Object> _currentDisplayTargets = new List<Object>();

        private static Component _specificComponentTarget = null;

        private const string TOOLS_MENU_ITEM_PATH = "Tools/Context Exporter";

        [MenuItem(TOOLS_MENU_ITEM_PATH)]
        public static void ShowWindowMenu()
        {
            _specificComponentTarget = null;
            // ExportMode is directly accessible as it's in the same namespace
            ExportMode mode = Selection.objects.Length > 0 ? ExportMode.FromCurrentSelection : ExportMode.ActiveSceneRoots;
            _initialTargetsFromContextMenu.Clear();
            if (mode == ExportMode.FromCurrentSelection)
            {
                _initialTargetsFromContextMenu.AddRange(Selection.objects);
            }
            ShowWindow(false, mode, "Context Exporter");
        }

        private const string ASSET_CONTEXT_MENU_PATH = "Assets/Export Asset(s) to Context";

        [MenuItem(ASSET_CONTEXT_MENU_PATH, false, 1000)]
        private static void ExportAssetsToContext()
        {
            _initialTargetsFromContextMenu.Clear();
            _initialTargetsFromContextMenu.AddRange(Selection.objects.Where(o => o != null && AssetDatabase.Contains(o) && !(o is Component)).ToArray());

            if (_initialTargetsFromContextMenu.Count == 0 && Selection.objects.Length > 0) {
                Debug.LogWarning("Context Exporter: No exportable assets found in current project selection.");
                return;
            }
            if (_initialTargetsFromContextMenu.Count == 0) return;

            _specificComponentTarget = null;
            ShowWindow(true, ExportMode.FromCurrentSelection, "Context Exporter");
        }

        [MenuItem(ASSET_CONTEXT_MENU_PATH, true)]
        private static bool ExportAssetsToContextValidation()
        {
            return Selection.objects.Any(o => o != null && AssetDatabase.Contains(o) && !(o is Component));
        }

        private const string GAMEOBJECT_CONTEXT_MENU_PATH = "GameObject/Export Selection to Context";

        [MenuItem(GAMEOBJECT_CONTEXT_MENU_PATH, false, 1000)]
        private static void ExportGameObjectsToContext()
        {
            _initialTargetsFromContextMenu.Clear();
            _initialTargetsFromContextMenu.AddRange(Selection.gameObjects);
            if (_initialTargetsFromContextMenu.Count == 0) return;

            _specificComponentTarget = null;
            ShowWindow(true, ExportMode.FromCurrentSelection, "Context Exporter");
        }

        [MenuItem(GAMEOBJECT_CONTEXT_MENU_PATH, true)]
        private static bool ExportGameObjectsToContextValidation()
        {
            return Selection.gameObjects.Length > 0;
        }

        public static void OpenForSingleComponent(Component component)
        {
            _initialTargetsFromContextMenu.Clear();
            _specificComponentTarget = component;
            if (component != null)
            {
                _initialTargetsFromContextMenu.Add(component);
            }
            ShowWindow(true, ExportMode.SpecificComponentOnly, "Context Exporter");
        }

        public static void ShowWindow(bool fromContextMenuInvoked, ExportMode desiredMode, string windowTitle)
        {
            ContextExporterWindow window = GetWindow<ContextExporterWindow>(windowTitle);
            window._exportMode = desiredMode;
            window.UpdateGUIDisplayTargets();
            _initialTargetsFromContextMenu.Clear();
            window.Focus();
        }

        void OnEnable()
        {
            Selection.selectionChanged += OnUnitySelectionChanged;
            if (_exportMode != ExportMode.SpecificComponentOnly) {
                _specificComponentTarget = null;
            }
            UpdateGUIDisplayTargets();
        }

        void OnDisable()
        {
            Selection.selectionChanged -= OnUnitySelectionChanged;
        }

        void OnUnitySelectionChanged()
        {
            if (_exportMode == ExportMode.FromCurrentSelection)
            {
                _specificComponentTarget = null;
                UpdateGUIDisplayTargets(true);
            }
        }

        private void UpdateGUIDisplayTargets(bool useCurrentSelectionFromUnity = false)
        {
            _currentDisplayTargets.Clear();
            _previewData = "Targets changed. Generate data to refresh preview.";

            if (_exportMode == ExportMode.SpecificComponentOnly)
            {
                if (_initialTargetsFromContextMenu.Count > 0 && _initialTargetsFromContextMenu[0] is Component) {
                     _currentDisplayTargets.Add(_initialTargetsFromContextMenu[0]);
                } else if (_specificComponentTarget != null) {
                     _currentDisplayTargets.Add(_specificComponentTarget);
                }
            }
            else if (_exportMode == ExportMode.FromCurrentSelection)
            {
                var source = (useCurrentSelectionFromUnity || _initialTargetsFromContextMenu.Count == 0) ?
                                Selection.objects.Where(o => o != null).ToList() :
                                new List<Object>(_initialTargetsFromContextMenu);
                _currentDisplayTargets.AddRange(source);
            }
            else if (_exportMode == ExportMode.ActiveSceneRoots)
            {
                UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (activeScene.IsValid())
                {
                    _currentDisplayTargets.AddRange(activeScene.GetRootGameObjects());
                }
            }
            Repaint();
        }

        void OnGUI()
        {
            GUILayout.Label("Context Exporter", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUI.BeginChangeCheck();
            // ExportMode enum will be resolved from the namespace
            _exportMode = (ExportMode)EditorGUILayout.EnumPopup("Export Mode:", _exportMode);

            if (EditorGUI.EndChangeCheck())
            {
                if (_exportMode != ExportMode.SpecificComponentOnly) {
                    _specificComponentTarget = null;
                }
                if (_exportMode == ExportMode.SpecificComponentOnly && _specificComponentTarget == null) {
                    _exportMode = ExportMode.FromCurrentSelection;
                }
                UpdateGUIDisplayTargets(true);
            }

            if (_exportMode == ExportMode.SpecificComponentOnly)
            {
                if (_specificComponentTarget != null) {
                    EditorGUILayout.HelpBox($"Exporting component: {_specificComponentTarget.GetType().Name} from GameObject: {_specificComponentTarget.gameObject.name}", MessageType.Info);
                } else {
                    EditorGUILayout.HelpBox("Specific component mode, but no component targeted. Please re-select via context menu.", MessageType.Warning);
                }
                _includeInactiveGameObjects = EditorGUILayout.Toggle("Export if Parent GO is Inactive", _includeInactiveGameObjects);
                _includeDisabledComponents = EditorGUILayout.Toggle("Export Component if Disabled", _includeDisabledComponents);

                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.IntSlider("Max Hierarchy Depth (N/A):", _maxHierarchyDepth, 1, 50);
                EditorGUI.EndDisabledGroup();
            }
            else
            {
                _includeInactiveGameObjects = EditorGUILayout.Toggle("Include Inactive GameObjects", _includeInactiveGameObjects);
                _includeDisabledComponents = EditorGUILayout.Toggle("Include Disabled Components", _includeDisabledComponents);
                _maxHierarchyDepth = EditorGUILayout.IntSlider("Max Hierarchy Depth:", _maxHierarchyDepth, 1, 50);
            }

            EditorGUILayout.Space();
            GUILayout.Label("Current Export Targets:", EditorStyles.boldLabel);
            _scrollPositionObjects = EditorGUILayout.BeginScrollView(_scrollPositionObjects, GUILayout.MinHeight(80), GUILayout.MaxHeight(200));

            if (_currentDisplayTargets.Count == 0)
            {
                EditorGUILayout.HelpBox("No objects targeted. Select objects/component or change Export Mode.", MessageType.Info);
            }
            else
            {
                foreach (var target in _currentDisplayTargets)
                {
                    if (target != null)
                    {
                        string label = target.name;
                        if (target is Component compTarget) {
                            label = $"{compTarget.GetType().Name} (on {compTarget.gameObject.name})";
                        }
                        EditorGUILayout.ObjectField(label, target, target.GetType(), true, GUILayout.ExpandWidth(true));
                    }
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.Space();

            if (GUILayout.Button("Generate & Copy to Clipboard"))
            {
                bool hasTargets = (_exportMode == ExportMode.SpecificComponentOnly && _specificComponentTarget != null) ||
                                  (_exportMode != ExportMode.SpecificComponentOnly && _currentDisplayTargets.Count > 0);
                if (!hasTargets) { EditorUtility.DisplayDialog("No Targets", "No objects are targeted for export.", "OK"); }
                else
                {
                    string data = GenerateDataJson();
                    _previewData = data;
                    if (!string.IsNullOrEmpty(data) && data != "{}" && !data.StartsWith("No data generated") && !data.StartsWith("No specific component"))
                    {
                        EditorGUIUtility.systemCopyBuffer = data;
                        Debug.Log("Context Exporter: Data copied to clipboard.");
                        ShowNotification(new GUIContent("Data copied to clipboard!"));
                    } else {
                        Debug.LogWarning("Context Exporter: No data generated for current targets/settings. Output: " + data);
                        ShowNotification(new GUIContent("No data generated!"));
                    }
                }
            }

            if (GUILayout.Button("Generate & Save to File"))
            {
                bool hasTargets = (_exportMode == ExportMode.SpecificComponentOnly && _specificComponentTarget != null) ||
                                  (_exportMode != ExportMode.SpecificComponentOnly && _currentDisplayTargets.Count > 0);
                if (!hasTargets) { EditorUtility.DisplayDialog("No Targets", "No objects are targeted for export.", "OK"); }
                else
                {
                    string data = GenerateDataJson();
                    _previewData = data;
                     if (!string.IsNullOrEmpty(data) && data != "{}" && !data.StartsWith("No data generated") && !data.StartsWith("No specific component"))
                    {
                        string filename = "context_export_data";
                        if (_exportMode == ExportMode.SpecificComponentOnly && _specificComponentTarget != null) {
                            filename = $"context_export_component_{_specificComponentTarget.gameObject.name}_{_specificComponentTarget.GetType().Name}";
                        } else if (_currentDisplayTargets.Count == 1 && _currentDisplayTargets[0] != null) {
                            filename = $"context_export_{_currentDisplayTargets[0].name}";
                        } else if (_currentDisplayTargets.Count > 1) {
                            filename = $"context_export_multiple_items";
                        }

                        string path = EditorUtility.SaveFilePanel("Save Context Data", "", filename, "json");
                        if (!string.IsNullOrEmpty(path)) {
                            System.IO.File.WriteAllText(path, data);
                            Debug.Log($"Context Exporter: Data saved to: {path}");
                            ShowNotification(new GUIContent($"Data saved to: {System.IO.Path.GetFileName(path)}"));
                        }
                    }  else {
                         Debug.LogWarning("Context Exporter: No data generated for current targets/settings. Output: " + data);
                         ShowNotification(new GUIContent("No data generated!"));
                    }
                }
            }

            EditorGUILayout.Space();
            GUILayout.Label("Preview (first 1000 chars):", EditorStyles.miniBoldLabel);
            _scrollPositionPreview = EditorGUILayout.BeginScrollView(_scrollPositionPreview, GUILayout.ExpandHeight(true));
            if (GUILayout.Button("Refresh Preview"))
                _previewData = GenerateDataJson(true);
            EditorGUILayout.TextArea(_previewData.Length > 1000 ? _previewData.Substring(0, 1000) + "..." : _previewData, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        private string GenerateDataJson(bool previewOnly = false)
        {
            // FullJsonDataV2 will be resolved from the namespace
            FullJsonDataV2 fullData = new FullJsonDataV2();

            if (_exportMode == ExportMode.SpecificComponentOnly)
            {
                if (_specificComponentTarget == null)
                {
                    return previewOnly ? "No specific component targeted." : "{}";
                }

                GameObject parentGo = _specificComponentTarget.gameObject;
                if (!_includeInactiveGameObjects && !IsActiveForExport(parentGo)) {
                     return previewOnly ? $"Parent GameObject '{parentGo.name}' is inactive and not included." : "{}";
                }

                bool isTargetComponentEnabled = ReadEnabled(_specificComponentTarget);

                if (!_includeDisabledComponents && !isTargetComponentEnabled) {
                    return previewOnly ? $"Component '{_specificComponentTarget.GetType().Name}' is disabled and not included." : "{}";
                }

                // ComponentDataContextual will be resolved from the namespace
                fullData.specificComponent = new ComponentDataContextual
                {
                    parentGameObjectName = parentGo.name,
                    parentGameObjectInstanceID = parentGo.GetEntityId().ToString(),
                    isParentGameObjectActiveInHierarchy = parentGo.activeInHierarchy,
                    type = _specificComponentTarget.GetType().FullName,
                    instanceID = _specificComponentTarget.GetEntityId().ToString(),
                    componentIsEnabled = isTargetComponentEnabled,
                    properties = ExtractProperties(_specificComponentTarget)
                };
            }
            else
            {
                if (_currentDisplayTargets.Count == 0)
                {
                     return previewOnly ? "No objects selected for preview in current mode." : "{}";
                }

                // GameObjectData and AssetData will be resolved from the namespace
                List<GameObjectData> gameObjectsData = new List<GameObjectData>();
                List<AssetData> assetsData = new List<AssetData>();

                foreach (var target in _currentDisplayTargets)
                {
                    if (target == null) continue;
                    if (target is GameObject go)
                    {
                        ProcessGameObjectRecursive(go, gameObjectsData, 0);
                    }
                    else if (target is Object && !(target is Component) && AssetDatabase.Contains(target))
                    {
                        ProcessAsset(target, assetsData);
                    }
                }
                fullData.gameObjects = gameObjectsData.Count > 0 ? gameObjectsData : null;
                fullData.assets = assetsData.Count > 0 ? assetsData : null;
            }

            if (fullData.specificComponent == null && fullData.gameObjects == null && fullData.assets == null) {
                return previewOnly ? "No data generated for current targets/settings." : "{}";
            }

            return JsonUtility.ToJson(fullData, true);
        }

        // GameObjectData, TransformData, ComponentData will be resolved from the namespace
        private void ProcessGameObjectRecursive(GameObject go, List<GameObjectData> dataList, int depth)
        {
            if (go == null) return;

            bool isTopLevelInSelection = _currentDisplayTargets.Contains(go);

            if (isTopLevelInSelection)
            {
                if (!_includeInactiveGameObjects && !IsActiveForExport(go)) return;
            }
            else
            {
                if (!_includeInactiveGameObjects && !go.activeSelf) return;
            }

            if (depth >= _maxHierarchyDepth && _maxHierarchyDepth > 0 ) return;

            string layerNameStr = "UnknownLayer";
            try
            {
                if (go.layer >= 0 && go.layer <= 31)
                {
                    layerNameStr = LayerMask.LayerToName(go.layer);
                    if (string.IsNullOrEmpty(layerNameStr))
                    {
                        layerNameStr = $"Layer {go.layer} (Unnamed)";
                    }
                }
                else
                {
                    layerNameStr = $"InvalidLayerIndex:{go.layer}";
                }
            }
            catch (System.Exception ex)
            {
                layerNameStr = $"ErrorFetchingLayerName ({go.layer}): {ex.GetType().Name}";
                Debug.LogWarning($"Error fetching layer name for GameObject '{go.name}' (layer int: {go.layer}): {ex.Message}");
            }

            GameObjectData goData = new GameObjectData
            {
                name = go.name,
                assetPath = AssetDatabase.GetAssetPath(go),
                isPrefabAsset = PrefabUtility.IsPartOfPrefabAsset(go),
                instanceID = go.GetEntityId().ToString(),
                isActiveSelf = go.activeSelf,
                isActiveInHierarchy = go.activeInHierarchy,
                tag = go.tag,
                layer = layerNameStr,
                transformInfo = new TransformData
                {
                    position = go.transform.position,
                    rotation = go.transform.eulerAngles,
                    localScale = go.transform.localScale,
                    localPosition = go.transform.localPosition,
                    localRotation = go.transform.localEulerAngles
                },
                components = new List<ComponentData>()
            };

            Component[] components = go.GetComponents<Component>();
            foreach (Component component in components)
            {
                if (component == null) continue;

                bool isComponentEnabled = ReadEnabled(component);
                if (!_includeDisabledComponents && !isComponentEnabled) continue;

                ComponentData compData = new ComponentData
                {
                    type = component.GetType().FullName,
                    componentIsEnabled = isComponentEnabled,
                    instanceID = component.GetEntityId().ToString(),
                    properties = ExtractProperties(component)
                };
                goData.components.Add(compData);
            }
            if(goData.components.Count == 0) goData.components = null;
            dataList.Add(goData);

            if ((_maxHierarchyDepth <= 0 || depth < _maxHierarchyDepth - 1))
            {
                goData.children = new List<GameObjectData>();
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    ProcessGameObjectRecursive(go.transform.GetChild(i).gameObject, goData.children, depth + 1);
                }
                if (goData.children.Count == 0) goData.children = null;
            }
        }

        // AssetData will be resolved from the namespace
        private void ProcessAsset(Object asset, List<AssetData> assetDataList)
        {
            if (asset == null) return;
            AssetData assetInfo = new AssetData
            {
                name = asset.name,
                instanceID = asset.GetEntityId().ToString(),
                type = asset.GetType().FullName,
                assetPath = AssetDatabase.GetAssetPath(asset),
                properties = ExtractProperties(asset)
            };
            assetDataList.Add(assetInfo);
        }

        // Prefab assets are not active scene instances. Inspect their saved active flags.
        private static bool IsActiveForExport(GameObject go)
        {
            if (!EditorUtility.IsPersistent(go)) return go.activeInHierarchy;
            for (Transform t = go.transform; t != null; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        // Read only serialized enabled state; never invoke arbitrary property getters.
        private static bool ReadEnabled(Component component)
        {
            using (var serialized = new SerializedObject(component))
            {
                var enabled = serialized.FindProperty("m_Enabled");
                if (enabled == null) return true;
                if (enabled.propertyType == SerializedPropertyType.Boolean) return enabled.boolValue;
                if (enabled.propertyType == SerializedPropertyType.Integer) return enabled.intValue != 0;
                return true;
            }
        }

        // Walk every serialized property, including hidden fields, array elements and
        // UnityEvent persistent calls. Full property paths preserve nested structure.
        // No ApplyModifiedProperties, setters or reflection-based getter calls.
        private List<PropertyData> ExtractProperties(Object obj)
        {
            var result = new List<PropertyData>();
            if (obj == null) return result;
            try
            {
                using (var serialized = new SerializedObject(obj))
                using (var property = serialized.GetIterator())
                {
                    var visitedManagedReferences = new HashSet<long>();
                    bool enterChildren = true;
                    while (property.Next(enterChildren))
                    {
                        // Descend only when children may contain additional information.
                        // Typed leaf values already include their complete readable value.
                        switch (property.propertyType)
                        {
                            case SerializedPropertyType.String:
                            case SerializedPropertyType.Vector2:
                            case SerializedPropertyType.Vector3:
                            case SerializedPropertyType.Vector4:
                            case SerializedPropertyType.Quaternion:
                            case SerializedPropertyType.Color:
                            case SerializedPropertyType.ObjectReference:
                                enterChildren = false;
                                break;
                            default:
                                // Preserve nested objects, arrays and unfamiliar types.
                                enterChildren = true;
                                break;
                        }
                        var item = new PropertyData { name = property.propertyPath, propertyType = property.propertyType.ToString() };
                        try { item.value = ReadProperty(property); }
                        catch (System.Exception ex) { item.value = "Read error: " + ex.GetType().Name; }
                        result.Add(item);
                        // Object references are recorded, not recursively dereferenced.
                        // Managed reference cycles/aliases are handled by tracking IDs below.
                        if (property.propertyType == SerializedPropertyType.ManagedReference)
                        {
                            long id = property.managedReferenceId;
                            if (id < 0 || !visitedManagedReferences.Add(id)) enterChildren = false;
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                result.Add(new PropertyData { name = "<serialization error>", value = ex.Message });
            }
            return result;
        }

        private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        private static string Vector(params float[] values) => "(" + string.Join(", ", values.Select(v => v.ToString("R", CultureInfo.InvariantCulture))) + ")";

        // Use Unity's typed serialized accessors, not the inspected object's getters.
        private static string ReadProperty(SerializedProperty p)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.Generic: return p.isArray ? "Array (size: " + p.arraySize + ")" : "Object";
                case SerializedPropertyType.Integer: return p.longValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Boolean: return p.boolValue ? "True" : "False";
                case SerializedPropertyType.Float: return Number(p.doubleValue);
                case SerializedPropertyType.String: return p.stringValue;
                case SerializedPropertyType.Color: var c = p.colorValue; return Vector(c.r,c.g,c.b,c.a);
                case SerializedPropertyType.ObjectReference: return DescribeReference(p.objectReferenceValue);
                case SerializedPropertyType.LayerMask: return p.intValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Enum:
                    int index = p.enumValueIndex;
                    return index >= 0 && index < p.enumNames.Length ? p.enumNames[index] + " (" + p.intValue + ")" : p.intValue.ToString();
                case SerializedPropertyType.Vector2: var v2 = p.vector2Value; return Vector(v2.x,v2.y);
                case SerializedPropertyType.Vector3: var v3 = p.vector3Value; return Vector(v3.x,v3.y,v3.z);
                case SerializedPropertyType.Vector4: var v4 = p.vector4Value; return Vector(v4.x,v4.y,v4.z,v4.w);
                case SerializedPropertyType.Quaternion: var q = p.quaternionValue; return Vector(q.x,q.y,q.z,q.w);
                case SerializedPropertyType.Rect: var r = p.rectValue; return Vector(r.x,r.y,r.width,r.height);
                case SerializedPropertyType.Bounds: var b = p.boundsValue; return Vector(b.center.x,b.center.y,b.center.z,b.size.x,b.size.y,b.size.z);
                case SerializedPropertyType.Vector2Int: return p.vector2IntValue.ToString();
                case SerializedPropertyType.Vector3Int: return p.vector3IntValue.ToString();
                case SerializedPropertyType.RectInt: return p.rectIntValue.ToString();
                case SerializedPropertyType.BoundsInt: return p.boundsIntValue.ToString();
                case SerializedPropertyType.ArraySize: return p.intValue.ToString();
                case SerializedPropertyType.Character: return p.intValue.ToString();
                case SerializedPropertyType.ManagedReference: return p.managedReferenceFullTypename + " (ID: " + p.managedReferenceId + ")";
                case SerializedPropertyType.AnimationCurve:
                    var curve = p.animationCurveValue;
                    return "pre=" + curve.preWrapMode + "; post=" + curve.postWrapMode + "; keys=" + string.Join("; ", curve.keys.Select(k => Vector(k.time,k.value,k.inTangent,k.outTangent,k.inWeight,k.outWeight) + " " + k.weightedMode));
                default: return "Unsupported serialized type: " + p.propertyType;
            }
        }

        // Record references without loading or instantiating the referenced asset.
        private static string DescribeReference(Object obj)
        {
            if (obj == null) return "null";
            string path = AssetDatabase.GetAssetPath(obj);
            return obj.GetType().Name + " \"" + obj.name + "\" (ID:" + obj.GetEntityId() + ")" + (string.IsNullOrEmpty(path) ? "" : " Path: '" + path + "'");
        }
    }

    // --- Data structures (FullJsonDataV2, ComponentDataContextual, AssetData, GameObjectData, TransformData, ComponentData, PropertyData) ---
    // These are now also within the ShamanicArts.ContextExporter.Editor namespace

    [System.Serializable]
    public class FullJsonDataV2
    {
        public ComponentDataContextual specificComponent;
        public List<GameObjectData> gameObjects;
        public List<AssetData> assets;
    }

    [System.Serializable]
    public class ComponentDataContextual
    {
        public string parentGameObjectName;
        public string parentGameObjectInstanceID;
        public bool isParentGameObjectActiveInHierarchy;
        public string type;
        public string instanceID;
        public bool componentIsEnabled;
        public List<PropertyData> properties;
    }

    [System.Serializable]
    public class AssetData
    {
        public string name;
        public string instanceID;
        public string type;
        public string assetPath;
        public List<PropertyData> properties;
    }

    [System.Serializable]
    public class GameObjectData
    {
        public string assetPath;
        public bool isPrefabAsset;
        public string name;
        public string instanceID;
        public bool isActiveSelf;
        public bool isActiveInHierarchy;
        public string tag;
        public string layer;
        public TransformData transformInfo;
        public List<ComponentData> components;
        public List<GameObjectData> children;
    }

    [System.Serializable]
    public class TransformData
    {
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 localScale;
        public Vector3 localPosition;
        public Vector3 localRotation;
    }

    [System.Serializable]
    public class ComponentData
    {
        public bool componentIsEnabled;
        public string type;
        public string instanceID;
        public List<PropertyData> properties;
    }

    [System.Serializable]
    public class PropertyData
    {
        public string propertyType;
        public string name;
        public string value;
    }
} 
