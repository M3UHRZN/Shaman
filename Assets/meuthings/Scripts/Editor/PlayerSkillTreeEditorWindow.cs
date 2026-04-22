using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// Oyuncu yetenek ağacı node'larını görsel olarak konumlandırmak ve düzenlemek için editör penceresi.
/// Window > Player Skill Tree Editor menüsünden açılır.
/// SkillTreeEditorWindow'un fork'u — PlayerSkillTreeData + PlayerSkillNode tiplerini kullanır.
/// </summary>
public class PlayerSkillTreeEditorWindow : EditorWindow
{
    private PlayerSkillTreeData _data;
    private Vector2 _canvasOffset = new Vector2(300, 100);
    private float _zoom = 1f;

    // Drag
    private int _draggingIndex = -1;
    private Vector2 _dragStartMousePos;
    private Vector2 _dragStartNodePos;

    // Selection
    private int _selectedIndex = -1;
    private Vector2 _inspectorScroll;

    // Node görsel boyutları
    private const float NODE_WIDTH = 200f;
    private const float NODE_HEIGHT = 190f;
    private const float GRID_SIZE = 20f;
    private const float INSPECTOR_WIDTH = 320f;

    // Renkler
    private static readonly Color COLOR_ATTACK_UNLOCK  = new Color(0.2f, 0.7f, 0.8f, 1f); // Teal
    private static readonly Color COLOR_TIER_UPGRADE   = new Color(0.3f, 0.7f, 0.3f, 1f); // Yeşil
    private static readonly Color COLOR_STAT_PERK      = new Color(0.6f, 0.3f, 0.8f, 1f); // Mor
    private static readonly Color COLOR_SELECTED       = new Color(1f,   0.9f, 0.3f, 1f); // Sarı
    private static readonly Color COLOR_CONNECTION     = new Color(0.7f, 0.7f, 0.7f, 0.6f);
    private static readonly Color COLOR_BG             = new Color(0.18f, 0.18f, 0.18f, 1f);
    private static readonly Color COLOR_GRID           = new Color(0.25f, 0.25f, 0.25f, 0.3f);
    private static readonly Color COLOR_INSPECTOR_BG   = new Color(0.22f, 0.22f, 0.22f, 1f);

    [MenuItem("Window/Player Skill Tree Editor")]
    public static void ShowWindow()
    {
        var window = GetWindow<PlayerSkillTreeEditorWindow>("Player Skill Tree Editor");
        window.minSize = new Vector2(900, 500);
    }

    private void OnEnable()
    {
        if (_data == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:PlayerSkillTreeData");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                _data = AssetDatabase.LoadAssetAtPath<PlayerSkillTreeData>(path);
            }
        }
    }

    private void OnGUI()
    {
        DrawToolbar();

        if (_data == null)
        {
            EditorGUILayout.HelpBox("PlayerSkillTreeData atanmadı. Yukarıdaki alandan atayın.", MessageType.Warning);
            return;
        }

        float toolbarH = 20f;
        float totalW = position.width;
        float totalH = position.height - toolbarH;

        Rect inspectorRect = new Rect(0, toolbarH, INSPECTOR_WIDTH, totalH);
        DrawInspectorPanel(inspectorRect);

        Rect canvasRect = new Rect(INSPECTOR_WIDTH, toolbarH, totalW - INSPECTOR_WIDTH, totalH);

        GUI.BeginClip(canvasRect);
        Rect localCanvas = new Rect(0, 0, canvasRect.width, canvasRect.height);

        EditorGUI.DrawRect(localCanvas, COLOR_BG);
        DrawGrid(localCanvas, GRID_SIZE * _zoom, COLOR_GRID * 0.5f);
        DrawGrid(localCanvas, GRID_SIZE * _zoom * 5f, COLOR_GRID);

        HandleCanvasInput(localCanvas);
        DrawConnections();
        DrawNodes();

        GUI.EndClip();

        if (_draggingIndex >= 0)
            Repaint();
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // TOOLBAR
    // ══════════════════════════════════════════════════════════════════════════════

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        EditorGUI.BeginChangeCheck();
        _data = (PlayerSkillTreeData)EditorGUILayout.ObjectField(
            _data, typeof(PlayerSkillTreeData), false, GUILayout.Width(250));
        if (EditorGUI.EndChangeCheck()) Repaint();

        GUILayout.FlexibleSpace();

        // Renk göstergesi (legend)
        DrawLegendChip(COLOR_ATTACK_UNLOCK, "Unlock");
        DrawLegendChip(COLOR_TIER_UPGRADE, "Upgrade");
        DrawLegendChip(COLOR_STAT_PERK, "Perk");

        GUILayout.Space(8);

        // Node Ekle butonu
        if (GUILayout.Button("+ Node", EditorStyles.toolbarButton, GUILayout.Width(60)))
        {
            Undo.RecordObject(_data, "Add Player Skill Node");
            var newNode = new PlayerSkillNode
            {
                nodeId = $"node_{_data.nodes.Count}",
                displayName = "Yeni Node",
                uiPosition = new Vector2(0, 0)
            };
            _data.nodes.Add(newNode);
            _selectedIndex = _data.nodes.Count - 1;
            EditorUtility.SetDirty(_data);
            Repaint();
        }

        // Seçili node'u sil
        if (GUILayout.Button("Sil", EditorStyles.toolbarButton, GUILayout.Width(40)))
        {
            if (_selectedIndex >= 0 && _selectedIndex < _data.nodes.Count)
            {
                Undo.RecordObject(_data, "Delete Player Skill Node");
                _data.nodes.RemoveAt(_selectedIndex);
                _selectedIndex = -1;
                EditorUtility.SetDirty(_data);
                Repaint();
            }
        }

        GUILayout.Space(8);

        GUILayout.Label($"Zoom: {_zoom:F1}x", GUILayout.Width(70));
        if (GUILayout.Button("−", EditorStyles.toolbarButton, GUILayout.Width(22)))
        { _zoom = Mathf.Max(0.3f, _zoom - 0.1f); Repaint(); }
        if (GUILayout.Button("+", EditorStyles.toolbarButton, GUILayout.Width(22)))
        { _zoom = Mathf.Min(3f, _zoom + 0.1f); Repaint(); }

        GUILayout.Space(8);

        if (GUILayout.Button("Sıfırla", EditorStyles.toolbarButton, GUILayout.Width(50)))
        { _zoom = 1f; _canvasOffset = new Vector2(300, 100); Repaint(); }

        EditorGUILayout.EndHorizontal();
    }

    private static void DrawLegendChip(Color color, string label)
    {
        Rect r = EditorGUILayout.GetControlRect(GUILayout.Width(55), GUILayout.Height(16));
        EditorGUI.DrawRect(new Rect(r.x, r.y + 2, 10, 12), color);
        GUI.Label(new Rect(r.x + 13, r.y, 42, 16), label, EditorStyles.miniLabel);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // CANVAS — GRID
    // ══════════════════════════════════════════════════════════════════════════════

    private void DrawGrid(Rect rect, float spacing, Color color)
    {
        if (spacing < 5f) return;

        Handles.BeginGUI();
        Handles.color = color;

        float offX = _canvasOffset.x % spacing;
        float offY = _canvasOffset.y % spacing;

        for (float x = offX; x < rect.width; x += spacing)
            Handles.DrawLine(new Vector3(x, 0), new Vector3(x, rect.height));

        for (float y = offY; y < rect.height; y += spacing)
            Handles.DrawLine(new Vector3(0, y), new Vector3(rect.width, y));

        Handles.color = Color.white;
        Handles.EndGUI();
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // CANVAS — NODE ÇİZİMİ
    // ══════════════════════════════════════════════════════════════════════════════

    private void DrawNodes()
    {
        if (_data.nodes == null) return;

        for (int i = 0; i < _data.nodes.Count; i++)
        {
            var node = _data.nodes[i];
            if (node == null) continue;

            Rect nodeRect = GetNodeRect(node);
            bool isSelected = i == _selectedIndex;

            EditorGUI.DrawRect(new Rect(nodeRect.x + 3, nodeRect.y + 3,
                nodeRect.width, nodeRect.height), new Color(0, 0, 0, 0.3f));

            Color nodeColor = GetNodeColor(node.type);
            EditorGUI.DrawRect(nodeRect, nodeColor);

            if (isSelected)
                DrawBorder(nodeRect, COLOR_SELECTED, 2);
            else
                DrawBorder(nodeRect, new Color(1, 1, 1, 0.2f), 1);

            int zoomedFontTitle = (int)Mathf.Max(9, Mathf.RoundToInt(11 * _zoom));
            int zoomedFontSub = (int)Mathf.Max(7, Mathf.RoundToInt(9 * _zoom));

            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = Color.white },
                fontSize = zoomedFontTitle
            };
            GUIStyle subStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = new Color(1, 1, 1, 0.7f) },
                fontSize = zoomedFontSub
            };

            float pad = 4f * _zoom;
            Rect titleRect = new Rect(nodeRect.x + pad, nodeRect.y + pad,
                nodeRect.width - pad * 2, 20f * _zoom);
            Rect idRect = new Rect(nodeRect.x + pad, nodeRect.y + 20f * _zoom,
                nodeRect.width - pad * 2, 14f * _zoom);
            Rect typeRect = new Rect(nodeRect.x + pad, nodeRect.y + 34f * _zoom,
                nodeRect.width - pad * 2, 14f * _zoom);
            Rect costRect = new Rect(nodeRect.x + pad, nodeRect.y + 48f * _zoom,
                nodeRect.width - pad * 2, 14f * _zoom);

            string displayName = string.IsNullOrEmpty(node.displayName) ? node.nodeId : node.displayName;
            GUI.Label(titleRect, displayName, titleStyle);
            GUI.Label(idRect, $"[{node.nodeId}]", subStyle);
            GUI.Label(typeRect, node.type.ToString(), subStyle);

            string costText = "";
            if (node.goldCost > 0) costText += $"G:{node.goldCost} ";
            if (node.soulCost > 0) costText += $"S:{node.soulCost}";
            if (!string.IsNullOrEmpty(costText))
                GUI.Label(costRect, costText.Trim(), subStyle);
        }
    }

    private static Color GetNodeColor(PlayerSkillNodeType type)
    {
        switch (type)
        {
            case PlayerSkillNodeType.AttackUnlock: return COLOR_ATTACK_UNLOCK;
            case PlayerSkillNodeType.AttackTierUpgrade: return COLOR_TIER_UPGRADE;
            case PlayerSkillNodeType.StatPerk: return COLOR_STAT_PERK;
            default: return COLOR_STAT_PERK;
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // CANVAS — BAĞLANTI ÇİZGİLERİ
    // ══════════════════════════════════════════════════════════════════════════════

    private void DrawConnections()
    {
        if (_data.nodes == null) return;

        var nodeMap = new Dictionary<string, PlayerSkillNode>();
        foreach (var n in _data.nodes)
        {
            if (n != null && !string.IsNullOrEmpty(n.nodeId))
                nodeMap[n.nodeId] = n;
        }

        Handles.BeginGUI();

        foreach (var node in _data.nodes)
        {
            if (node == null || node.prerequisiteNodeIds == null) continue;

            Rect toRect = GetNodeRect(node);
            Vector2 toCenter = toRect.center;

            foreach (var prereqId in node.prerequisiteNodeIds)
            {
                if (!nodeMap.TryGetValue(prereqId, out var fromNode)) continue;

                Rect fromRect = GetNodeRect(fromNode);
                Vector2 fromCenter = fromRect.center;

                if (_data.lineCurvature < 0.01f)
                {
                    Handles.color = COLOR_CONNECTION;
                    Handles.DrawAAPolyLine(_data.lineWidth, fromCenter, toCenter);
                }
                else
                {
                    float tangent = Mathf.Max(
                        Mathf.Abs(toCenter.y - fromCenter.y),
                        Mathf.Abs(toCenter.x - fromCenter.x)
                    ) * _data.lineCurvature;
                    tangent = Mathf.Max(tangent, 20f);

                    Vector2 fromTangent = fromCenter + new Vector2(0, tangent);
                    Vector2 toTangent   = toCenter   - new Vector2(0, tangent);

                    Handles.DrawBezier(
                        fromCenter, toCenter,
                        fromTangent, toTangent,
                        COLOR_CONNECTION, null, _data.lineWidth);
                }

                Vector2 dir = (toCenter - fromCenter).normalized;
                float arrowSize = 8f * _zoom;
                Vector2 arrowBase = toCenter - dir * (arrowSize + 2f);
                Vector2 arrowPerp = new Vector2(-dir.y, dir.x) * arrowSize * 0.4f;

                Handles.color = COLOR_CONNECTION;
                Handles.DrawAAConvexPolygon(
                    (Vector3)toCenter,
                    (Vector3)(arrowBase + arrowPerp),
                    (Vector3)(arrowBase - arrowPerp));
            }
        }

        Handles.EndGUI();
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // CANVAS — INPUT
    // ══════════════════════════════════════════════════════════════════════════════

    private void HandleCanvasInput(Rect canvasRect)
    {
        Event e = Event.current;

        if (e.type == EventType.ScrollWheel && canvasRect.Contains(e.mousePosition + canvasRect.position))
        {
            _zoom -= e.delta.y * 0.05f;
            _zoom = Mathf.Clamp(_zoom, 0.3f, 3f);
            e.Use(); Repaint();
        }

        if (e.type == EventType.MouseDrag && e.button == 2)
        {
            _canvasOffset += e.delta;
            e.Use(); Repaint();
        }

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            int hitIndex = HitTestNode(e.mousePosition);
            if (hitIndex >= 0)
            {
                if (_selectedIndex != hitIndex)
                    GUI.FocusControl(null);

                _selectedIndex = hitIndex;
                _draggingIndex = hitIndex;
                _dragStartMousePos = e.mousePosition;
                _dragStartNodePos = _data.nodes[hitIndex].uiPosition;

                e.Use(); Repaint();
            }
            else
            {
                GUI.FocusControl(null);
                _selectedIndex = -1;
                e.Use(); Repaint();
            }
        }

        if (e.type == EventType.MouseDrag && e.button == 0 && _draggingIndex >= 0)
        {
            var node = _data.nodes[_draggingIndex];
            if (node != null)
            {
                Vector2 mouseDelta = (e.mousePosition - _dragStartMousePos) / _zoom;
                mouseDelta.y = -mouseDelta.y;
                Vector2 newPos = _dragStartNodePos + mouseDelta;

                if (e.control)
                {
                    newPos.x = Mathf.Round(newPos.x / GRID_SIZE) * GRID_SIZE;
                    newPos.y = Mathf.Round(newPos.y / GRID_SIZE) * GRID_SIZE;
                }

                Undo.RecordObject(_data, "Move Player Skill Node");
                node.uiPosition = newPos;
                EditorUtility.SetDirty(_data);
            }
            e.Use(); Repaint();
        }

        if (e.type == EventType.MouseUp && e.button == 0)
            _draggingIndex = -1;
    }

    private int HitTestNode(Vector2 mousePos)
    {
        for (int i = _data.nodes.Count - 1; i >= 0; i--)
        {
            var node = _data.nodes[i];
            if (node == null) continue;
            if (GetNodeRect(node).Contains(mousePos))
                return i;
        }
        return -1;
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // INSPECTOR PANELİ
    // ══════════════════════════════════════════════════════════════════════════════

    private void DrawInspectorPanel(Rect rect)
    {
        EditorGUI.DrawRect(rect, COLOR_INSPECTOR_BG);

        GUILayout.BeginArea(new Rect(rect.x, rect.y, rect.width, rect.height));
        _inspectorScroll = EditorGUILayout.BeginScrollView(_inspectorScroll);

        EditorGUILayout.LabelField("Çizgi Ayarları", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

        Undo.RecordObject(_data, "Edit Line Settings");
        EditorGUI.BeginChangeCheck();
        _data.lineCurvature = EditorGUILayout.Slider("Eğrilik", _data.lineCurvature, 0f, 1f);
        _data.lineWidth = EditorGUILayout.Slider("Kalınlık", _data.lineWidth, 1f, 10f);
        _data.lineLockedColor = EditorGUILayout.ColorField("Kilitli Renk", _data.lineLockedColor);
        _data.lineUnlockedColor = EditorGUILayout.ColorField("Açık Renk", _data.lineUnlockedColor);
        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(_data);
            Repaint();
        }

        EditorGUI.indentLevel--;
        EditorGUILayout.Space(12);

        if (_selectedIndex >= 0 && _selectedIndex < _data.nodes.Count)
        {
            var node = _data.nodes[_selectedIndex];
            if (node != null) DrawNodeInspector(node);
        }
        else
        {
            EditorGUILayout.HelpBox("Bir node seçin (sol tık) veya '+ Node' ile ekleyin.", MessageType.Info);
        }

        EditorGUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawNodeInspector(PlayerSkillNode node)
    {
        Undo.RecordObject(_data, "Edit Player Skill Node");

        // ── Kimlik ───────────────────────────────────────────────────────────────
        EditorGUILayout.LabelField("Kimlik", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        node.nodeId      = EditorGUILayout.TextField("Node ID", node.nodeId);
        node.displayName = EditorGUILayout.TextField("Görünen İsim", node.displayName);
        node.description = EditorGUILayout.TextField("Açıklama", node.description);
        node.icon = (Sprite)EditorGUILayout.ObjectField("İkon", node.icon, typeof(Sprite), false);
        EditorGUI.indentLevel--;
        EditorGUILayout.Space(8);

        // ── Tip & Hedef ───────────────────────────────────────────────────────────
        EditorGUILayout.LabelField("Tip & Hedef", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

        node.type = (PlayerSkillNodeType)EditorGUILayout.EnumPopup("Node Tipi", node.type);

        switch (node.type)
        {
            case PlayerSkillNodeType.AttackUnlock:
                node.targetAttackData = (AttackData)EditorGUILayout.ObjectField(
                    "Saldırı SO", node.targetAttackData, typeof(AttackData), false);
                break;

            case PlayerSkillNodeType.AttackTierUpgrade:
                node.targetUpgradeData = (PlayerAttackUpgradeData)EditorGUILayout.ObjectField(
                    "Upgrade SO", node.targetUpgradeData, typeof(PlayerAttackUpgradeData), false);
                break;

            case PlayerSkillNodeType.StatPerk:
                node.targetPerkData = (PlayerPerkData)EditorGUILayout.ObjectField(
                    "Perk SO", node.targetPerkData, typeof(PlayerPerkData), false);
                break;
        }

        EditorGUI.indentLevel--;
        EditorGUILayout.Space(8);

        // ── Maliyet ──────────────────────────────────────────────────────────────
        EditorGUILayout.LabelField("Maliyet", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

        node.goldCost = EditorGUILayout.IntField("Altın", node.goldCost);
        node.soulCost = EditorGUILayout.IntField("Ruh", node.soulCost);

        EditorGUILayout.LabelField("Item Maliyetleri:");
        if (node.itemCosts == null) node.itemCosts = new List<ItemCost>();

        for (int i = 0; i < node.itemCosts.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            node.itemCosts[i].item = (ItemData)EditorGUILayout.ObjectField(
                node.itemCosts[i].item, typeof(ItemData), false, GUILayout.Width(140));
            node.itemCosts[i].amount = EditorGUILayout.IntField(
                node.itemCosts[i].amount, GUILayout.Width(50));

            if (GUILayout.Button("×", GUILayout.Width(22)))
            { node.itemCosts.RemoveAt(i); break; }

            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("+ Item Ekle", GUILayout.Width(100)))
            node.itemCosts.Add(new ItemCost());

        EditorGUI.indentLevel--;
        EditorGUILayout.Space(8);

        // ── Gereksinimler ────────────────────────────────────────────────────────
        EditorGUILayout.LabelField("Gereksinimler (Prerequisite IDs)", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

        if (node.prerequisiteNodeIds == null)
            node.prerequisiteNodeIds = new List<string>();

        for (int i = 0; i < node.prerequisiteNodeIds.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            node.prerequisiteNodeIds[i] = EditorGUILayout.TextField(node.prerequisiteNodeIds[i]);

            if (GUILayout.Button("×", GUILayout.Width(22)))
            { node.prerequisiteNodeIds.RemoveAt(i); break; }

            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("+ Gereksinim Ekle", GUILayout.Width(140)))
            node.prerequisiteNodeIds.Add("");

        EditorGUI.indentLevel--;
        EditorGUILayout.Space(8);

        // ── Konum ────────────────────────────────────────────────────────────────
        EditorGUILayout.LabelField("UI Konumu", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        node.uiPosition = EditorGUILayout.Vector2Field("Pozisyon", node.uiPosition);
        EditorGUI.indentLevel--;

        EditorUtility.SetDirty(_data);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // YARDIMCILAR
    // ══════════════════════════════════════════════════════════════════════════════

    private Rect GetNodeRect(PlayerSkillNode node)
    {
        float w = NODE_WIDTH * _zoom;
        float h = NODE_HEIGHT * _zoom;
        Vector2 pos = new Vector2(
            node.uiPosition.x * _zoom + _canvasOffset.x,
            -node.uiPosition.y * _zoom + _canvasOffset.y
        );
        return new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h);
    }

    private static void DrawBorder(Rect rect, Color color, float thickness)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y,                  rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness,   rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.y,                  thickness,  rect.height), color);
        EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y,   thickness,  rect.height), color);
    }
}
