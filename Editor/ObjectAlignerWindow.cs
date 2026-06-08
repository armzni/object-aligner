using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Armzni.ObjectAligner.Editor
{
    public class ObjectAlignerWindow : EditorWindow
    {
        private enum AlignAxis
        {
            X,
            Y,
            Z
        }

        private enum AlignMode
        {
            Distribute,
            MatchCoordinate
        }

        private enum MatchTarget
        {
            Min,
            Average,
            Max
        }

        private enum SortOrder
        {
            HierarchyOrder,
            SelectionOrder,
            PositionAscending,
            PositionDescending
        }

        private enum FormationShape
        {
            Circle
        }

        private enum FormationPlane
        {
            XY,
            XZ,
            YZ
        }

        private enum FormationCenterMode
        {
            SelectionAverage,
            Custom
        }

        private enum RotationMode
        {
            KeepOriginal,
            LookAtCenter,
            LookAwayFromCenter
        }

        // Serialized fields (prefer "fieldName" over "_fieldName" per rule)
        [SerializeField] private int selectedTab = 0;
        [SerializeField] private AlignAxis alignAxis = AlignAxis.X;
        [SerializeField] private AlignMode alignMode = AlignMode.Distribute;
        [SerializeField] private MatchTarget matchTarget = MatchTarget.Average;
        [SerializeField] private SortOrder sortOrder = SortOrder.HierarchyOrder;
        [SerializeField] private float padding = 1f;
        [SerializeField] private bool useBoundsForPadding = true;

        [SerializeField] private FormationShape formationShape = FormationShape.Circle;
        [SerializeField] private FormationCenterMode formationCenterMode = FormationCenterMode.SelectionAverage;
        [SerializeField] private Vector3 customCenter = Vector3.zero;
        [SerializeField] private FormationPlane formationPlane = FormationPlane.XZ;
        [SerializeField] private float radius = 5f;
        [SerializeField] private float startAngle = 0f;
        [SerializeField] private RotationMode rotationMode = RotationMode.KeepOriginal;
        [SerializeField] private bool autoApply = true;

        // Normal private fields (prefer "_fieldName" per rule)
        private Vector2 _scrollPosition;

        [MenuItem("Tools/Object Aligner & Formation")]
        public static void ShowWindow()
        {
            var window = GetWindow<ObjectAlignerWindow>("Object Aligner");
            window.minSize = new Vector2(380, 520);
            window.Show();
        }

        private void OnGUI()
        {
            DrawHeader();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            // Display active selection count
            var selectedObjects = GetSelectedGameObjects();
            DrawSelectionInfo(selectedObjects.Length);

            EditorGUILayout.Space(5);

            if (selectedObjects.Length < 2)
            {
                string[] tabs = { "Align & Distribute", "Formations" };
                selectedTab = GUILayout.Toolbar(selectedTab, tabs, GUILayout.Height(30));

                EditorGUILayout.Space(10);

                EditorGUILayout.BeginVertical("box");
                autoApply = EditorGUILayout.ToggleLeft("Auto-apply changes in Realtime", autoApply, EditorStyles.boldLabel);
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(10);

                EditorGUILayout.HelpBox("Select 2 or more active GameObjects in the scene to align or arrange them.", MessageType.Info);
            }
            else
            {
                // Begin change check to apply realtime updates (including tab switches)
                EditorGUI.BeginChangeCheck();

                string[] tabs = { "Align & Distribute", "Formations" };
                selectedTab = GUILayout.Toolbar(selectedTab, tabs, GUILayout.Height(30));

                EditorGUILayout.Space(10);

                EditorGUILayout.BeginVertical("box");
                autoApply = EditorGUILayout.ToggleLeft("Auto-apply changes in Realtime", autoApply, EditorStyles.boldLabel);
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(10);

                if (selectedTab == 0)
                {
                    DrawAlignPanel(selectedObjects);
                }
                else
                {
                    DrawFormationPanel(selectedObjects);
                }

                // If changes occurred and autoApply is enabled, execute the tool immediately
                if (EditorGUI.EndChangeCheck() && autoApply)
                {
                    ExecuteOperation(selectedObjects);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginVertical("box");
            var titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                fixedHeight = 30
            };
            titleStyle.normal.textColor = EditorGUIUtility.isProSkin ? new Color(0.3f, 0.8f, 1f) : new Color(0f, 0.4f, 0.7f);
            
            EditorGUILayout.LabelField("Object Aligner & Formation", titleStyle);
            
            var subtitleStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("Modern layout with realtime feedback and visual controls", subtitleStyle);
            EditorGUILayout.EndVertical();
        }

        private void DrawSelectionInfo(int count)
        {
            EditorGUILayout.BeginHorizontal("box");
            EditorGUILayout.LabelField("Selected GameObjects:", EditorStyles.boldLabel, GUILayout.Width(150));
            var style = new GUIStyle(EditorStyles.boldLabel);
            if (count >= 2)
            {
                style.normal.textColor = new Color(0.2f, 0.8f, 0.2f);
                EditorGUILayout.LabelField($"{count} objects (Active)", style);
            }
            else
            {
                style.normal.textColor = new Color(0.9f, 0.3f, 0.3f);
                EditorGUILayout.LabelField($"{count} (Need 2+)", style);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawAlignPanel(GameObject[] selectedObjects)
        {
            var sectionHeaderStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 12 };
            sectionHeaderStyle.normal.textColor = EditorGUIUtility.isProSkin ? Color.white : Color.black;

            EditorGUILayout.LabelField("Alignment Settings", sectionHeaderStyle);
            EditorGUILayout.BeginVertical("box");

            // Mode Selection Toolbar
            EditorGUILayout.LabelField("Alignment Mode", EditorStyles.miniBoldLabel);
            string[] modes = { "Distribute (Spacing)", "Match Coordinates" };
            alignMode = (AlignMode)GUILayout.Toolbar((int)alignMode, modes, GUILayout.Height(25));

            EditorGUILayout.Space(10);

            // Axis Selector Buttons (Color-coded)
            EditorGUILayout.LabelField("Select Axis", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            Color oldBg = GUI.backgroundColor;
            
            // X Axis Button - Red
            GUI.backgroundColor = alignAxis == AlignAxis.X ? new Color(1f, 0.4f, 0.4f) : new Color(0.7f, 0.7f, 0.7f);
            if (GUILayout.Button("X Axis", GUILayout.Height(24))) { alignAxis = AlignAxis.X; }
            
            // Y Axis Button - Green
            GUI.backgroundColor = alignAxis == AlignAxis.Y ? new Color(0.4f, 1f, 0.4f) : new Color(0.7f, 0.7f, 0.7f);
            if (GUILayout.Button("Y Axis", GUILayout.Height(24))) { alignAxis = AlignAxis.Y; }
            
            // Z Axis Button - Blue
            GUI.backgroundColor = alignAxis == AlignAxis.Z ? new Color(0.4f, 0.6f, 1f) : new Color(0.7f, 0.7f, 0.7f);
            if (GUILayout.Button("Z Axis", GUILayout.Height(24))) { alignAxis = AlignAxis.Z; }
            
            GUI.backgroundColor = oldBg;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            if (alignMode == AlignMode.Distribute)
            {
                EditorGUILayout.LabelField("Sorting Strategy", EditorStyles.miniBoldLabel);
                string[] sortNames = { "Hierarchy Order", "Selection Order", "Position Asc", "Position Desc" };
                sortOrder = (SortOrder)GUILayout.SelectionGrid((int)sortOrder, sortNames, 2, GUILayout.Height(40));

                EditorGUILayout.Space(10);

                padding = EditorGUILayout.Slider("Spacing / Padding", padding, -50f, 50f);
                useBoundsForPadding = EditorGUILayout.Toggle("Use Renderer Bounds", useBoundsForPadding);
            }
            else if (alignMode == AlignMode.MatchCoordinate)
            {
                EditorGUILayout.LabelField("Align Coordinate Target", EditorStyles.miniBoldLabel);
                string[] targets = { "Minimum", "Average", "Maximum" };
                matchTarget = (MatchTarget)GUILayout.Toolbar((int)matchTarget, targets, GUILayout.Height(22));
            }

            EditorGUILayout.EndVertical();

            // Only show manual button if autoApply is disabled
            if (!autoApply)
            {
                EditorGUILayout.Space(15);
                GUI.backgroundColor = new Color(0.3f, 0.8f, 1f);
                if (GUILayout.Button(alignMode == AlignMode.Distribute ? "Distribute Objects" : "Match Coordinates", GUILayout.Height(35)))
                {
                    ExecuteOperation(selectedObjects);
                }
                GUI.backgroundColor = oldBg;
            }
        }

        private void DrawFormationPanel(GameObject[] selectedObjects)
        {
            var sectionHeaderStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 12 };
            sectionHeaderStyle.normal.textColor = EditorGUIUtility.isProSkin ? Color.white : Color.black;
            Color oldBg = GUI.backgroundColor;

            EditorGUILayout.LabelField("Formation Settings", sectionHeaderStyle);
            EditorGUILayout.BeginVertical("box");

            formationShape = (FormationShape)EditorGUILayout.EnumPopup("Shape", formationShape);

            EditorGUILayout.Space(8);

            // Plane Selector Toolbar
            EditorGUILayout.LabelField("Alignment Plane", EditorStyles.miniBoldLabel);
            string[] planes = { "XY Plane", "XZ Plane", "YZ Plane" };
            formationPlane = (FormationPlane)GUILayout.Toolbar((int)formationPlane, planes, GUILayout.Height(22));

            EditorGUILayout.Space(8);

            // Center Mode Selector Toolbar
            EditorGUILayout.LabelField("Center Mode", EditorStyles.miniBoldLabel);
            string[] centers = { "Selection Average", "Custom Origin" };
            formationCenterMode = (FormationCenterMode)GUILayout.Toolbar((int)formationCenterMode, centers, GUILayout.Height(22));

            if (formationCenterMode == FormationCenterMode.Custom)
            {
                EditorGUILayout.Space(5);
                customCenter = EditorGUILayout.Vector3Field("Custom Center Position", customCenter);
            }

            EditorGUILayout.Space(8);

            radius = EditorGUILayout.Slider("Radius", radius, 0.1f, 100f);
            startAngle = EditorGUILayout.Slider("Start Angle (Deg)", startAngle, -360f, 360f);

            EditorGUILayout.Space(8);

            // Rotation Alignment Toolbar
            EditorGUILayout.LabelField("Object Rotation Mode", EditorStyles.miniBoldLabel);
            string[] rotNames = { "Keep Rotations", "Face Inward", "Face Outward" };
            rotationMode = (RotationMode)GUILayout.Toolbar((int)rotationMode, rotNames, GUILayout.Height(22));

            EditorGUILayout.EndVertical();

            // Only show manual button if autoApply is disabled
            if (!autoApply)
            {
                EditorGUILayout.Space(15);
                GUI.backgroundColor = new Color(0.4f, 0.9f, 0.4f);
                if (GUILayout.Button("Apply Formation", GUILayout.Height(35)))
                {
                    ExecuteOperation(selectedObjects);
                }
                GUI.backgroundColor = oldBg;
            }
        }

        private void ExecuteOperation(GameObject[] selectedObjects)
        {
            if (selectedTab == 0)
            {
                if (alignMode == AlignMode.Distribute)
                {
                    ApplyDistribution(selectedObjects);
                }
                else
                {
                    ApplyCoordinateMatching(selectedObjects);
                }
            }
            else
            {
                ApplyFormation(selectedObjects);
            }
        }

        private GameObject[] GetSelectedGameObjects()
        {
            return Selection.gameObjects
                .Where(go => go != null && go.activeInHierarchy)
                .ToArray();
        }

        private void ApplyDistribution(GameObject[] objects)
        {
            int axisIndex = (int)alignAxis;
            GameObject[] sortedObjects = SortObjects(objects, alignAxis, sortOrder);

            Undo.RecordObjects(sortedObjects.Select(go => go.transform).ToArray(), "Distribute Objects");

            // Store starting coordinate of the first object to start distributing from
            Vector3 startPos = sortedObjects[0].transform.position;

            if (useBoundsForPadding)
            {
                // We space objects so their bounds boundaries have exactly 'padding' space between them.
                for (int i = 1; i < sortedObjects.Length; i++)
                {
                    var prevGo = sortedObjects[i - 1];
                    var currGo = sortedObjects[i];

                    Bounds prevBounds = GetObjectBounds(prevGo);
                    Bounds currBounds = GetObjectBounds(currGo);

                    float prevMax = prevBounds.max[axisIndex];
                    float currMin = currBounds.min[axisIndex];
                    float currPivot = currGo.transform.position[axisIndex];

                    // Find where the pivot needs to be so that the current object's boundary min is at (prevMax + padding)
                    float targetMin = prevMax + padding;
                    float pivotOffsetFromMin = currPivot - currMin;
                    float newPivotPos = targetMin + pivotOffsetFromMin;

                    // Snap other axes to match the starting object's position
                    Vector3 pos = startPos;
                    pos[axisIndex] = newPivotPos;
                    currGo.transform.position = pos;
                }
            }
            else
            {
                // Simple distribute by pivot coordinates
                for (int i = 1; i < sortedObjects.Length; i++)
                {
                    var prevGo = sortedObjects[i - 1];
                    var currGo = sortedObjects[i];

                    float prevPivot = prevGo.transform.position[axisIndex];
                    float newPivotPos = prevPivot + padding;

                    // Snap other axes to match the starting object's position
                    Vector3 pos = startPos;
                    pos[axisIndex] = newPivotPos;
                    currGo.transform.position = pos;
                }
            }
        }

        private void ApplyCoordinateMatching(GameObject[] objects)
        {
            int axisIndex = (int)alignAxis;
            Undo.RecordObjects(objects.Select(go => go.transform).ToArray(), "Match Coordinates");

            float targetCoord = 0f;

            if (matchTarget == MatchTarget.Average)
            {
                float sum = 0f;
                foreach (var go in objects)
                {
                    sum += go.transform.position[axisIndex];
                }
                targetCoord = sum / objects.Length;
            }
            else if (matchTarget == MatchTarget.Min)
            {
                float minVal = float.MaxValue;
                foreach (var go in objects)
                {
                    minVal = Mathf.Min(minVal, go.transform.position[axisIndex]);
                }
                targetCoord = minVal;
            }
            else if (matchTarget == MatchTarget.Max)
            {
                float maxVal = float.MinValue;
                foreach (var go in objects)
                {
                    maxVal = Mathf.Max(maxVal, go.transform.position[axisIndex]);
                }
                targetCoord = maxVal;
            }

            foreach (var go in objects)
            {
                Vector3 pos = go.transform.position;
                pos[axisIndex] = targetCoord;
                go.transform.position = pos;
            }
        }

        private void ApplyFormation(GameObject[] objects)
        {
            if (formationShape == FormationShape.Circle)
            {
                Undo.RecordObjects(objects.Select(go => go.transform).ToArray(), "Circle Formation");

                Vector3 center = GetFormationCenter(objects);
                float angleStep = 360f / objects.Length;

                for (int i = 0; i < objects.Length; i++)
                {
                    var go = objects[i];
                    float angle = startAngle + i * angleStep;
                    float rad = angle * Mathf.Deg2Rad;

                    Vector3 newPos = Vector3.zero;

                    if (formationPlane == FormationPlane.XY)
                    {
                        newPos = new Vector3(
                            center.x + radius * Mathf.Cos(rad),
                            center.y + radius * Mathf.Sin(rad),
                            center.z
                        );
                    }
                    else if (formationPlane == FormationPlane.XZ)
                    {
                        newPos = new Vector3(
                            center.x + radius * Mathf.Cos(rad),
                            center.y,
                            center.z + radius * Mathf.Sin(rad)
                        );
                    }
                    else if (formationPlane == FormationPlane.YZ)
                    {
                        newPos = new Vector3(
                            center.x,
                            center.y + radius * Mathf.Cos(rad),
                            center.z + radius * Mathf.Sin(rad)
                        );
                    }

                    go.transform.position = newPos;

                    if (rotationMode == RotationMode.LookAtCenter)
                    {
                        Vector3 lookDir = center - newPos;
                        if (lookDir != Vector3.zero)
                        {
                            go.transform.rotation = Quaternion.LookRotation(lookDir);
                        }
                    }
                    else if (rotationMode == RotationMode.LookAwayFromCenter)
                    {
                        Vector3 lookDir = newPos - center;
                        if (lookDir != Vector3.zero)
                        {
                            go.transform.rotation = Quaternion.LookRotation(lookDir);
                        }
                    }
                }
            }
        }

        private Vector3 GetFormationCenter(GameObject[] objects)
        {
            if (formationCenterMode == FormationCenterMode.SelectionAverage)
            {
                Vector3 sum = Vector3.zero;
                foreach (var go in objects)
                {
                    sum += go.transform.position;
                }
                return sum / objects.Length;
            }
            return customCenter;
        }

        private GameObject[] SortObjects(GameObject[] objects, AlignAxis axis, SortOrder sort)
        {
            int axisIndex = (int)axis;
            switch (sort)
            {
                case SortOrder.HierarchyOrder:
                    var list = objects.ToList();
                    list.Sort(CompareHierarchy);
                    return list.ToArray();

                case SortOrder.SelectionOrder:
                    return objects;

                case SortOrder.PositionAscending:
                    return objects.OrderBy(go => go.transform.position[axisIndex]).ToArray();

                case SortOrder.PositionDescending:
                    return objects.OrderByDescending(go => go.transform.position[axisIndex]).ToArray();

                default:
                    return objects;
            }
        }

        private int CompareHierarchy(GameObject a, GameObject b)
        {
            if (a == b) return 0;
            if (a == null) return -1;
            if (b == null) return 1;

            List<Transform> pathA = GetPath(a.transform);
            List<Transform> pathB = GetPath(b.transform);

            int minLen = Mathf.Min(pathA.Count, pathB.Count);
            for (int i = 0; i < minLen; i++)
            {
                if (pathA[i] != pathB[i])
                {
                    return pathA[i].GetSiblingIndex().CompareTo(pathB[i].GetSiblingIndex());
                }
            }
            return pathA.Count.CompareTo(pathB.Count);
        }

        private List<Transform> GetPath(Transform t)
        {
            List<Transform> path = new List<Transform>();
            while (t != null)
            {
                path.Insert(0, t);
                t = t.parent;
            }
            return path;
        }

        private Bounds GetObjectBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(go.transform.position, Vector3.zero);
            }
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }
    }
}
