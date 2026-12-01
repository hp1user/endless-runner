using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EndlessRunner.Audio;
using UI.DamageNumbers;
using EndlessRunner.UI;
using TMPro;

public class DataManagerWindow : EditorWindow
{
    private ListView _itemListView;
    private VisualElement _inspectorContainer;
    private TextField _newItemNameField;
    private ToolbarSearchField _searchField;
    
    // Preview Elements
    private VisualElement _previewBackground;
    private VisualElement _previewIcon;
    private Label _previewTitle;
    private Label _previewDesc;
    private Label _previewValue; // The +20% label
    
    // Quick Sprite Previews
    private VisualElement _quickIcon;
    private VisualElement _quickBg;
    private VisualElement _quickSel;
    private VisualElement _spriteAssignmentsSection;
    
    private Label _listHeaderLabel;
    private Label _previewHeaderLabel;

    private List<UpgradeCard> _upgradeCards = new List<UpgradeCard>();
    private List<UpgradeCard> _filteredCards = new List<UpgradeCard>();
    private List<ScriptableObject> _items = new List<ScriptableObject>();
    private List<ScriptableObject> _filteredItems = new List<ScriptableObject>();
    private ScriptableObject _selectedItem;

    // Enemy Database Support
    private EnemyDatabase _enemyDatabase;
    private List<EnemyEntry> _enemyList = new List<EnemyEntry>();
    private List<EnemyEntry> _filteredEnemies = new List<EnemyEntry>();
    private EnemyEntry _selectedEnemy;

    // Audio Database Support
    private AudioDatabase _audioDatabase;

    // Damage Number Settings Support
    private DamageNumberSettings _damageNumberSettings;

    // Buff Modal Settings Support
    private BuffModalSettings _buffModalSettings;
    private ToolbarMenu _dataTypeMenu;

        // Loot & Drops Support
    private List<GameObject> _lootDropPrefabs = new List<GameObject>();
    private List<GameObject> _filteredLootDrops = new List<GameObject>();
    private GameObject _selectedLootDrop;

    private enum DataType { UpgradeCard, Weapon, Enemy, Audio, DamageNumbers, BuffModal, LootDrops }
    private DataType _currentDataType = DataType.UpgradeCard;

    [MenuItem("Tools/Endless Runner/Data Manager")]
    public static void ShowExample()
    {
        DataManagerWindow wnd = GetWindow<DataManagerWindow>();
        wnd.titleContent = new GUIContent("Data Manager");
    }

    public void CreateGUI()
    {
        var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Scripts/Editor/UI/DataManagerWindow.uxml");
        if (visualTree == null) return;
        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Scripts/Editor/UI/DataManagerStyle.uss");
        visualTree.CloneTree(rootVisualElement);
        if (styleSheet != null) rootVisualElement.styleSheets.Add(styleSheet);

        // References
        _itemListView = rootVisualElement.Q<ListView>("itemListView");
        _inspectorContainer = rootVisualElement.Q<VisualElement>("inspectorContainer");
        _newItemNameField = rootVisualElement.Q<TextField>("newItemNameField");
        _searchField = rootVisualElement.Q<ToolbarSearchField>("searchField");
        
        _previewBackground = rootVisualElement.Q<VisualElement>("previewBackground");
        _previewIcon = rootVisualElement.Q<VisualElement>("previewIcon");
        _previewTitle = rootVisualElement.Q<Label>("previewTitle");
        _previewDesc = rootVisualElement.Q<Label>("previewDesc");
        _previewValue = rootVisualElement.Q<Label>("previewValue");
        
        _quickIcon = rootVisualElement.Q<VisualElement>("quickIcon");
        _quickBg = rootVisualElement.Q<VisualElement>("quickBg");
        _quickSel = rootVisualElement.Q<VisualElement>("quickSel");
        _spriteAssignmentsSection = rootVisualElement.Q<VisualElement>("spriteAssignmentsSection");
        
        _listHeaderLabel = rootVisualElement.Q<Label>("listHeaderLabel");
        _previewHeaderLabel = rootVisualElement.Q<Label>("previewHeaderLabel");

        var createBtn = rootVisualElement.Q<Button>("createNewButton");
        var duplicateBtn = rootVisualElement.Q<Button>("duplicateButton");
        var refreshBtn = rootVisualElement.Q<ToolbarButton>("refreshButton");
        var settingsBtn = rootVisualElement.Q<ToolbarButton>("settingsButton");
        _dataTypeMenu = rootVisualElement.Q<ToolbarMenu>("dataTypeMenu");

        // Callbacks
        createBtn.clicked += CreateNewItem;
        duplicateBtn.clicked += DuplicateSelectedItem;
        refreshBtn.clicked += RefreshList;
        settingsBtn.clicked += OpenSettings;
        
        _searchField.RegisterValueChangedCallback(evt => FilterList(evt.newValue));
        
        _dataTypeMenu.menu.AppendAction("Upgrade Card", (a) => SetDataType(DataType.UpgradeCard), (a) => _currentDataType == DataType.UpgradeCard ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        _dataTypeMenu.menu.AppendAction("Weapon", (a) => SetDataType(DataType.Weapon), (a) => _currentDataType == DataType.Weapon ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        _dataTypeMenu.menu.AppendAction("Enemy", (a) => SetDataType(DataType.Enemy), (a) => _currentDataType == DataType.Enemy ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        _dataTypeMenu.menu.AppendAction("Audio & Sound System", (a) => SetDataType(DataType.Audio), (a) => _currentDataType == DataType.Audio ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        _dataTypeMenu.menu.AppendAction("Damage Numbers", (a) => SetDataType(DataType.DamageNumbers), (a) => _currentDataType == DataType.DamageNumbers ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        _dataTypeMenu.menu.AppendAction("Active Buffs UI & Theme", (a) => SetDataType(DataType.BuffModal), (a) => _currentDataType == DataType.BuffModal ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        _dataTypeMenu.menu.AppendAction("Loot & Drops", (a) => SetDataType(DataType.LootDrops), (a) => _currentDataType == DataType.LootDrops ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        
        _itemListView.makeItem = () => 
        {
            var container = new VisualElement { style = { flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween, alignItems = Align.Center } };
            
            var leftBox = new VisualElement { name = "leftBox", style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexGrow = 1, overflow = Overflow.Hidden } };
            leftBox.RegisterCallback<ClickEvent>(evt =>
            {
                if (leftBox.userData is System.Action onClick)
                {
                    onClick.Invoke();
                }
            });
            var badge = new Label { name = "itemBadge", style = { flexShrink = 0, whiteSpace = WhiteSpace.NoWrap } };
            badge.style.display = DisplayStyle.None;
            var label = new Label { name = "itemLabel" };
            label.AddToClassList("list-item");
            label.style.flexGrow = 1;
            leftBox.Add(badge);
            leftBox.Add(label);

            var btnContainer = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            
            var renameBtn = new Button { name = "renameBtn", text = "✎", style = { width = 25, height = 20, paddingLeft = 2, paddingRight = 2 } };
            var deleteBtn = new Button { name = "deleteBtn", text = "✖", style = { width = 25, height = 20, paddingLeft = 2, paddingRight = 2, backgroundColor = new StyleColor(new Color(0.6f, 0.2f, 0.2f)) } };
            
            btnContainer.Add(renameBtn);
            btnContainer.Add(deleteBtn);
            
            container.Add(leftBox);
            container.Add(btnContainer);
            
            return container;
        };

        _itemListView.bindItem = (element, i) =>
        {
            var leftBox = element.Q<VisualElement>("leftBox");
            var label = element.Q<Label>("itemLabel");
            var badge = element.Q<Label>("itemBadge");
            var renameBtn = element.Q<Button>("renameBtn");
            var deleteBtn = element.Q<Button>("deleteBtn");

            if (leftBox != null)
            {
                leftBox.userData = (System.Action)(() =>
                {
                    if (_currentDataType == DataType.Enemy)
                    {
                        if (i >= 0 && i < _filteredEnemies.Count)
                        {
                            _itemListView.SetSelection(i);
                            OnItemSelected(new object[] { _filteredEnemies[i] });
                        }
                    }
                    else if (_currentDataType == DataType.LootDrops)
                    {
                        if (i >= 0 && i < _filteredLootDrops.Count && _filteredLootDrops[i] != null)
                        {
                            _itemListView.SetSelection(i);
                            OnItemSelected(new object[] { _filteredLootDrops[i] });
                        }
                    }
                    else
                    {
                        if (i >= 0 && i < _filteredItems.Count && _filteredItems[i] != null)
                        {
                            _itemListView.SetSelection(i);
                            OnItemSelected(new object[] { _filteredItems[i] });
                        }
                    }
                });
            }

            if (_currentDataType == DataType.Enemy)
            {
                if (i < _filteredEnemies.Count && _filteredEnemies[i] != null)
                {
                    var enemy = _filteredEnemies[i];
                    label.text = string.IsNullOrEmpty(enemy.enemyName) ? "Unnamed Enemy" : enemy.enemyName;
                    label.style.display = DisplayStyle.Flex;

                    badge.style.display = DisplayStyle.Flex;
                    badge.ClearClassList();
                    badge.AddToClassList("badge");
                    switch (enemy.category)
                    {
                        case EnemyCategory.Standard:
                            badge.text = "STD";
                            badge.AddToClassList("badge-standard");
                            break;
                        case EnemyCategory.Elite:
                            badge.text = "ELITE";
                            badge.AddToClassList("badge-elite");
                            break;
                        case EnemyCategory.Boss:
                            badge.text = "BOSS";
                            badge.AddToClassList("badge-boss");
                            break;
                    }

                    renameBtn.clickable = new Clickable(() => 
                    {
                        var textField = new TextField { value = enemy.enemyName, style = { flexGrow = 1, marginRight = 5 } };
                        element.Q(className: "list-item").parent.Insert(1, textField);
                        label.style.display = DisplayStyle.None;
                        
                        textField.Focus();
                        textField.SelectAll();
                        
                        void ApplyRename()
                        {
                            if (textField.parent != null)
                            {
                                Undo.RecordObject(_enemyDatabase, "Rename Enemy");
                                enemy.enemyName = textField.value;
                                EditorUtility.SetDirty(_enemyDatabase);
                                label.text = enemy.enemyName;
                                label.style.display = DisplayStyle.Flex;
                                textField.parent.Remove(textField);
                                UpdatePreview();
                            }
                        }
                        
                        textField.RegisterCallback<FocusOutEvent>(evt => ApplyRename());
                        textField.RegisterCallback<KeyDownEvent>(evt => 
                        {
                            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) 
                                ApplyRename();
                            else if (evt.keyCode == KeyCode.Escape)
                            {
                                label.style.display = DisplayStyle.Flex;
                                if (textField.parent != null) textField.parent.Remove(textField);
                            }
                        });
                    });

                    deleteBtn.clickable = new Clickable(() => DeleteEnemy(enemy));
                }
            }
            else if (_currentDataType == DataType.LootDrops)
            {
                if (i < _filteredLootDrops.Count && _filteredLootDrops[i] != null)
                {
                    var prefab = _filteredLootDrops[i];
                    var loot = prefab.GetComponent<LootItem>();
                    label.text = prefab.name;
                    label.style.display = DisplayStyle.Flex;

                    badge.style.display = DisplayStyle.Flex;
                    badge.ClearClassList();
                    badge.AddToClassList("badge");

                    if (loot != null)
                    {
                        switch (loot.type)
                        {
                            case LootItem.LootType.Weapon:
                                badge.text = "WPN";
                                badge.AddToClassList("badge-boss");
                                break;
                            case LootItem.LootType.Ammo:
                                badge.text = "AMMO";
                                badge.AddToClassList("badge-elite");
                                break;
                            case LootItem.LootType.Health:
                            case LootItem.LootType.Armor:
                                badge.text = "ITEM";
                                badge.AddToClassList("badge-standard");
                                break;
                        }
                    }

                    renameBtn.style.display = DisplayStyle.None;
                    deleteBtn.style.display = DisplayStyle.None;
                }
            }
            else
            {
                if (i < _filteredItems.Count && _filteredItems[i] != null)
                {
                    var item = _filteredItems[i];
                    label.text = item.name;
                    label.style.display = DisplayStyle.Flex; // ensure visible

                    if (item is BuffModalSettings)
                    {
                        label.text = "Sci-Fi Buff Modal Settings";
                        badge.style.display = DisplayStyle.Flex;
                        badge.ClearClassList();
                        badge.AddToClassList("badge");
                        badge.AddToClassList("badge-rare");
                        badge.text = "THEME";
                        renameBtn.style.display = DisplayStyle.None;
                        deleteBtn.style.display = DisplayStyle.None;
                    }
                    else if (item is DamageNumberSettings)
                    {
                        label.text = "Damage Number Settings";
                        badge.style.display = DisplayStyle.Flex;
                        badge.ClearClassList();
                        badge.AddToClassList("badge");
                        badge.AddToClassList("badge-epic");
                        badge.text = "CONFIG";
                        renameBtn.style.display = DisplayStyle.None;
                        deleteBtn.style.display = DisplayStyle.None;
                    }
                    else if (item is AudioDatabase)
                    {
                        label.text = "Audio Database";
                        badge.style.display = DisplayStyle.Flex;
                        badge.ClearClassList();
                        badge.AddToClassList("badge");
                        badge.AddToClassList("badge-legendary");
                        badge.text = "AUDIO";
                        renameBtn.style.display = DisplayStyle.None;
                        deleteBtn.style.display = DisplayStyle.None;
                    }
                    else if (item is UpgradeCard card)
                    {
                        renameBtn.style.display = DisplayStyle.Flex;
                        deleteBtn.style.display = DisplayStyle.Flex;
                        badge.style.display = DisplayStyle.Flex;
                        badge.ClearClassList();
                        badge.AddToClassList("badge");
                        badge.text = card.rarity.ToString().ToUpper();
                        switch (card.rarity)
                        {
                            case CardRarity.Common:
                                badge.AddToClassList("badge-common");
                                break;
                            case CardRarity.Uncommon:
                                badge.AddToClassList("badge-uncommon");
                                break;
                            case CardRarity.Rare:
                                badge.AddToClassList("badge-rare");
                                break;
                            case CardRarity.Epic:
                                badge.AddToClassList("badge-epic");
                                break;
                            case CardRarity.Legendary:
                                badge.AddToClassList("badge-legendary");
                                break;
                            case CardRarity.Mythic:
                                badge.AddToClassList("badge-mythic");
                                break;
                            default:
                                badge.AddToClassList("badge-common");
                                break;
                        }
                    }
                    else
                    {
                        renameBtn.style.display = DisplayStyle.Flex;
                        deleteBtn.style.display = DisplayStyle.Flex;
                        badge.style.display = DisplayStyle.None;
                    }
                    
                    renameBtn.clickable = new Clickable(() => 
                    {
                        // Inline Rename Logic
                        var textField = new TextField { value = item.name, style = { flexGrow = 1, marginRight = 5 } };
                        element.Q(className: "list-item").parent.Insert(0, textField);
                        label.style.display = DisplayStyle.None;
                        
                        textField.Focus();
                        textField.SelectAll();
                        
                        void ApplyRename()
                        {
                            if (element.Contains(textField))
                            {
                                RenameItem(item, textField.value);
                                label.style.display = DisplayStyle.Flex;
                                element.Remove(textField);
                            }
                        }
                        
                        textField.RegisterCallback<FocusOutEvent>(evt => ApplyRename());
                        textField.RegisterCallback<KeyDownEvent>(evt => 
                        {
                            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) 
                                ApplyRename();
                            else if (evt.keyCode == KeyCode.Escape)
                            {
                                label.style.display = DisplayStyle.Flex;
                                element.Remove(textField);
                            }
                        });
                    });
                    
                    deleteBtn.clickable = new Clickable(() => DeleteItem(item));
                }
            }
        };
        _itemListView.selectionChanged += OnItemSelected;

        // Auto Refresh Preview on Inspector Change
        Undo.undoRedoPerformed += OnUndoRedo;
        
        // Dynamically scale the fixed 980x460 card to fit the available space perfectly
        var previewContainer = rootVisualElement.Q<VisualElement>(className: "preview-container");
        if (previewContainer != null)
        {
            previewContainer.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float availableWidth = evt.newRect.width;
                float availableHeight = evt.newRect.height;
                
                float scaleX = availableWidth / 980f;
                float scaleY = availableHeight / 460f;
                float scale = Mathf.Min(scaleX, scaleY) * 0.95f; // 95% to leave a tiny margin
                
                _previewBackground.transform.scale = new Vector3(scale, scale, 1f);
            });
        }
        
        RefreshList();
    }
    
    private void OnUndoRedo()
    {
        _itemListView?.RefreshItems();
        UpdatePreview();
    }

    private void OnDestroy()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
    }

    private void SetDataType(DataType newType)
    {
        _currentDataType = newType;
        _selectedItem = null;
        _selectedEnemy = null;
        _selectedLootDrop = null;
        _inspectorContainer.Clear();
        ClearPreview();
        if (_itemListView != null) _itemListView.ClearSelection();
        
        if (_dataTypeMenu != null)
        {
            _dataTypeMenu.text = newType switch
            {
                DataType.UpgradeCard => "Data Type: Upgrade Card",
                DataType.Weapon => "Data Type: Weapon",
                DataType.Enemy => "Data Type: Enemy",
                DataType.Audio => "Data Type: Audio",
                DataType.DamageNumbers => "Data Type: Damage Numbers",
                DataType.BuffModal => "Data Type: Buffs UI & Theme",
                DataType.LootDrops => "Data Type: Loot & Drops",
                _ => "Data Type"
            };
        }

        if (_listHeaderLabel != null)
        {
            _listHeaderLabel.text = newType switch
            {
                DataType.UpgradeCard => "Upgrade Cards",
                DataType.Weapon => "Weapons",
                DataType.Enemy => "Enemies",
                DataType.Audio => "Audio & Sound System",
                DataType.DamageNumbers => "Damage Numbers",
                DataType.BuffModal => "Buff Modal Config",
                DataType.LootDrops => "Loot & Drop Items",
                _ => "Items"
            };
        }
        
        if (_previewHeaderLabel != null)
        {
            _previewHeaderLabel.text = newType switch
            {
                DataType.UpgradeCard => "Card Preview",
                DataType.Weapon => "Weapon Preview",
                DataType.Enemy => "Enemy Preview",
                DataType.Audio => "Soundtrack & Audio Controls",
                DataType.DamageNumbers => "Damage Numbers Preview",
                DataType.BuffModal => "Sci-Fi Tablet Preview",
                DataType.LootDrops => "Drop Item Preview",
                _ => "Preview"
            };
        }

        if (_newItemNameField != null)
        {
            _newItemNameField.value = newType switch
            {
                DataType.UpgradeCard => "New Upgrade Card",
                DataType.Weapon => "New Weapon",
                DataType.Enemy => "New Enemy",
                DataType.Audio => "Audio System Active",
                DataType.DamageNumbers => "Damage Numbers Config",
                DataType.BuffModal => "Buff Modal Settings",
                DataType.LootDrops => "Loot & Drops Active",
                _ => "New Item"
            };
        }
            
        RefreshList();
    }

    private void OpenSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:CardRarityDatabase");
        CardRarityDatabase db = null;
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            db = AssetDatabase.LoadAssetAtPath<CardRarityDatabase>(path);
        }
        else
        {
            string dir = "Assets/ScriptableObjects/Settings";
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            db = ScriptableObject.CreateInstance<CardRarityDatabase>();
            AssetDatabase.CreateAsset(db, dir + "/CardRarityDatabase.asset");
            AssetDatabase.SaveAssets();
        }
        
        _selectedItem = db;
        _selectedEnemy = null;
        _itemListView.ClearSelection();
        
        _inspectorContainer.Clear();
        var serializedObject = new SerializedObject(db);
        var inspectorElement = new InspectorElement(serializedObject);
        inspectorElement.Bind(serializedObject);
        _inspectorContainer.Add(inspectorElement);
        
        ClearPreview();
    }

    private void RenameItem(ScriptableObject item, string newName)
    {
        if (item == null || string.IsNullOrEmpty(newName) || item.name == newName) return;

        string path = AssetDatabase.GetAssetPath(item);
        AssetDatabase.RenameAsset(path, newName);
        AssetDatabase.SaveAssets();
        RefreshList();
        
        // Re-select
        int index = _filteredItems.IndexOf(item);
        if (index >= 0)
        {
            _itemListView.SetSelection(index);
            _itemListView.ScrollToItem(index);
        }
    }

    private void DeleteItem(ScriptableObject item)
    {
        if (item == null) return;
        
        if (EditorUtility.DisplayDialog("Delete Asset", $"Are you sure you want to delete {item.name}?", "Delete", "Cancel"))
        {
            string path = AssetDatabase.GetAssetPath(item);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.SaveAssets();
            
            if (_selectedItem == item)
            {
                _selectedItem = null;
                _inspectorContainer.Clear();
                ClearPreview();
            }
            
            RefreshList();
        }
    }

    private void DeleteEnemy(EnemyEntry enemy)
    {
        if (enemy == null || _enemyDatabase == null) return;

        if (EditorUtility.DisplayDialog("Delete Enemy", $"Are you sure you want to delete {enemy.enemyName} from database?", "Delete", "Cancel"))
        {
            Undo.RecordObject(_enemyDatabase, "Delete Enemy");
            _enemyDatabase.enemyTypes.Remove(enemy);
            EditorUtility.SetDirty(_enemyDatabase);
            AssetDatabase.SaveAssets();

            if (_selectedEnemy == enemy)
            {
                _selectedEnemy = null;
                _inspectorContainer.Clear();
                ClearPreview();
            }

            RefreshList();
        }
    }

    private void LoadOrCreateEnemyDatabase()
    {
        if (_enemyDatabase != null) return;

        string[] guids = AssetDatabase.FindAssets("t:EnemyDatabase");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            _enemyDatabase = AssetDatabase.LoadAssetAtPath<EnemyDatabase>(path);
        }
        else
        {
            string dir = "Assets/3d/Enemy";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            _enemyDatabase = ScriptableObject.CreateInstance<EnemyDatabase>();
            AssetDatabase.CreateAsset(_enemyDatabase, dir + "/EnemyDatabase.asset");
            AssetDatabase.SaveAssets();
        }
    }

    private void LoadOrCreateAudioDatabase()
    {
        if (_audioDatabase != null) return;

        string assetPath = "Assets/Resources/Audio/AudioDatabase.asset";
        _audioDatabase = AssetDatabase.LoadAssetAtPath<AudioDatabase>(assetPath);
        if (_audioDatabase == null)
        {
            string dir = "Assets/Resources/Audio";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            _audioDatabase = ScriptableObject.CreateInstance<AudioDatabase>();
            AssetDatabase.CreateAsset(_audioDatabase, assetPath);
            AssetDatabase.SaveAssets();
        }
    }

    private void LoadOrCreateDamageNumberSettings()
    {
        if (_damageNumberSettings != null) return;

        string assetPath = "Assets/Resources/DamageNumberSettings.asset";
        _damageNumberSettings = AssetDatabase.LoadAssetAtPath<DamageNumberSettings>(assetPath);
        if (_damageNumberSettings == null)
        {
            string dir = "Assets/Resources";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            _damageNumberSettings = ScriptableObject.CreateInstance<DamageNumberSettings>();
            AssetDatabase.CreateAsset(_damageNumberSettings, assetPath);
            AssetDatabase.SaveAssets();
        }
    }

    private void LoadOrCreateBuffModalSettings()
    {
        if (_buffModalSettings != null) return;

        _buffModalSettings = BuffModalSettings.Instance;
        if (_buffModalSettings == null)
        {
            string assetPath = "Assets/Resources/BuffModalSettings.asset";
            _buffModalSettings = AssetDatabase.LoadAssetAtPath<BuffModalSettings>(assetPath);
            if (_buffModalSettings == null)
            {
                string dir = "Assets/Resources";
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                _buffModalSettings = ScriptableObject.CreateInstance<BuffModalSettings>();
                AssetDatabase.CreateAsset(_buffModalSettings, assetPath);
                AssetDatabase.SaveAssets();
            }
        }
    }

    private void RefreshList()
    {
        if (_currentDataType == DataType.Enemy)
        {
            LoadOrCreateEnemyDatabase();
        }
        else if (_currentDataType == DataType.Audio)
        {
            LoadOrCreateAudioDatabase();
            _items.Clear();
            if (_audioDatabase != null) _items.Add(_audioDatabase);
        }
        else if (_currentDataType == DataType.DamageNumbers)
        {
            LoadOrCreateDamageNumberSettings();
            _items.Clear();
            if (_damageNumberSettings != null) _items.Add(_damageNumberSettings);
        }
        else if (_currentDataType == DataType.BuffModal)
        {
            LoadOrCreateBuffModalSettings();
            _items.Clear();
            if (_buffModalSettings != null) _items.Add(_buffModalSettings);
        }
        else if (_currentDataType == DataType.LootDrops)
        {
            LoadLootDropPrefabs();
        }
        else
        {
            _items.Clear();
            string searchType = _currentDataType == DataType.UpgradeCard ? "t:UpgradeCard" : "t:WeaponData";
            string[] guids = AssetDatabase.FindAssets(searchType);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ScriptableObject item = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (item != null) _items.Add(item);
            }
        }
        
        FilterList(_searchField != null ? _searchField.value : "");
    }

        private void LoadLootDropPrefabs()
    {
        _lootDropPrefabs.Clear();
        string[] folders = new string[] { "Assets/Prefabs/Items/Ammo", "Assets/Prefabs/Items/Weapon" };
        foreach (var folder in folders)
        {
            if (Directory.Exists(folder))
            {
                var files = Directory.GetFiles(folder, "*.prefab");
                foreach (var file in files)
                {
                    if (file.EndsWith(".backup") || file.Contains(".backup")) continue;
                    string assetPath = file.Replace("\\", "/");
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab != null && prefab.GetComponent<LootItem>() != null)
                    {
                        _lootDropPrefabs.Add(prefab);
                    }
                }
            }
        }
        _lootDropPrefabs = _lootDropPrefabs.OrderBy(p => p.name).ToList();
    }

    private void FilterList(string query)
    {
        if (_currentDataType == DataType.Enemy)
        {
            LoadOrCreateEnemyDatabase();
            _enemyList = _enemyDatabase != null && _enemyDatabase.enemyTypes != null ? _enemyDatabase.enemyTypes : new List<EnemyEntry>();

            if (string.IsNullOrEmpty(query))
            {
                _filteredEnemies = new List<EnemyEntry>(_enemyList);
            }
            else
            {
                _filteredEnemies = _enemyList.Where(e => !string.IsNullOrEmpty(e.enemyName) && e.enemyName.ToLower().Contains(query.ToLower())).ToList();
            }

            _itemListView.itemsSource = _filteredEnemies;
            _itemListView.Rebuild();

            if (_filteredEnemies.Count > 0)
            {
                _itemListView.ClearSelection();
                _itemListView.SetSelection(0);
                OnItemSelected(new object[] { _filteredEnemies[0] });
            }
            else
            {
                _selectedEnemy = null;
                _inspectorContainer.Clear();
                ClearPreview();
            }
            return;
        }

        if (_currentDataType == DataType.LootDrops)
        {
            LoadLootDropPrefabs();
            if (string.IsNullOrEmpty(query))
            {
                _filteredLootDrops = new List<GameObject>(_lootDropPrefabs);
            }
            else
            {
                _filteredLootDrops = _lootDropPrefabs.Where(p => p != null && p.name.ToLower().Contains(query.ToLower())).ToList();
            }

            _itemListView.itemsSource = _filteredLootDrops;
            _itemListView.Rebuild();

            if (_filteredLootDrops.Count > 0)
            {
                _itemListView.ClearSelection();
                _itemListView.SetSelection(0);
                OnItemSelected(new object[] { _filteredLootDrops[0] });
            }
            else
            {
                _selectedLootDrop = null;
                _inspectorContainer.Clear();
                ClearPreview();
            }
            return;
        }

        if (string.IsNullOrEmpty(query))
        {
            _filteredItems = new List<ScriptableObject>(_items);
        }
        else
        {
            _filteredItems = _items.Where(c => c.name.ToLower().Contains(query.ToLower())).ToList();
        }

        _itemListView.itemsSource = _filteredItems;
        _itemListView.Rebuild();
        
        if (_filteredItems.Count > 0)
        {
            _itemListView.ClearSelection();
            _itemListView.SetSelection(0);
            OnItemSelected(new object[] { _filteredItems[0] });
        }
        else
        {
            _selectedItem = null;
            _inspectorContainer.Clear();
            ClearPreview();
        }
    }

    private void OnItemSelected(IEnumerable<object> selection)
    {
        _inspectorContainer.Clear();
        foreach (var obj in selection)
        {
            if (_currentDataType == DataType.Audio && _audioDatabase != null)
            {
                _selectedEnemy = null;
                _selectedItem = _audioDatabase;
                BuildAudioInspector(_audioDatabase);
                UpdatePreview();
                break;
            }
            else if (_currentDataType == DataType.DamageNumbers && _damageNumberSettings != null)
            {
                _selectedEnemy = null;
                _selectedItem = _damageNumberSettings;
                BuildDamageNumberInspector(_damageNumberSettings);
                UpdatePreview();
                break;
            }
            else if (_currentDataType == DataType.BuffModal && _buffModalSettings != null)
            {
                _selectedEnemy = null;
                _selectedItem = _buffModalSettings;
                BuildBuffModalInspector(_buffModalSettings);
                UpdatePreview();
                break;
            }
            else if (_currentDataType == DataType.Enemy && obj is EnemyEntry enemy)
            {
                _selectedEnemy = enemy;
                _selectedItem = null;
                BuildEnemyInspector(enemy);
                UpdatePreview();
                break;
            }
            else if (_currentDataType == DataType.LootDrops && obj is GameObject lootPrefab)
            {
                _selectedEnemy = null;
                _selectedItem = null;
                _selectedLootDrop = lootPrefab;
                BuildLootDropInspector(lootPrefab);
                UpdatePreview();
                break;
            }
            else if (obj is ScriptableObject item)
            {
                _selectedEnemy = null;
                _selectedItem = item;
                
                var serializedObject = new SerializedObject(item);
                var inspectorElement = new InspectorElement(serializedObject);
                inspectorElement.Bind(serializedObject);
                
                // Track all changes to the serialized object
                inspectorElement.TrackSerializedObjectValue(serializedObject, so =>
                {
                    if (item is UpgradeCard card)
                    {
                        var rarityProp = so.FindProperty("rarity");
                        if (rarityProp != null)
                        {
                            CardRarity newRarity = (CardRarity)rarityProp.enumValueIndex;
                            if (card.rarity != newRarity)
                            {
                                card.rarity = newRarity;
                                card.ApplyRaritySettings();
                                EditorUtility.SetDirty(card);
                                so.Update();
                            }
                        }
                    }
                    _itemListView.RefreshItems();
                    UpdatePreview();
                });

                if (item is WeaponData wpn)
                {
                    var audioSection = new VisualElement { style = { backgroundColor = new StyleColor(new Color(0.14f, 0.18f, 0.24f)), paddingLeft = 10, paddingRight = 10, paddingTop = 8, paddingBottom = 8, marginTop = 6, marginBottom = 8, borderTopLeftRadius = 5, borderTopRightRadius = 5, borderBottomLeftRadius = 5, borderBottomRightRadius = 5 } };
                    var audioHeader = new Label("Audio SFX Test & Controls") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 6, color = new StyleColor(new Color(0.4f, 0.8f, 1.0f)) } };
                    audioSection.Add(audioHeader);

                    var btnRow = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap } };

                    Button MakeAudioBtn(string label, System.Func<AudioClip> getClip)
                    {
                        var btn = new Button { text = label, style = { height = 24, paddingLeft = 8, paddingRight = 8, marginRight = 4, marginBottom = 4, backgroundColor = new StyleColor(new Color(0.18f, 0.45f, 0.25f)) } };
                        btn.clicked += () =>
                        {
                            AudioClip c = getClip();
                            if (c == null && _audioDatabase != null)
                            {
                                var prof = _audioDatabase.GetWeaponProfile(wpn.weaponID);
                                if (label.Contains("Auto")) c = prof?.autoFireClip ?? prof?.GetRandomFireClip(true);
                                else if (label.Contains("Fire")) c = prof?.GetRandomFireClip(false);
                                else if (label.Contains("Reload")) c = prof?.reloadClip;
                                else if (label.Contains("Empty")) c = prof?.emptyClickClip;
                                else if (label.Contains("Equip")) c = prof?.equipClip;
                            }
                            if (c != null) PlayClipPreview(c);
                        };
                        return btn;
                    }

                    btnRow.Add(MakeAudioBtn("▶ Fire", () => wpn.audioFire));
                    btnRow.Add(MakeAudioBtn("▶ Auto Fire", () => wpn.audioAutoFire));
                    btnRow.Add(MakeAudioBtn("▶ Reload", () => wpn.audioReload != null ? wpn.audioReload : (wpn.audioMagIn != null ? wpn.audioMagIn : wpn.audioMagOut)));
                    btnRow.Add(MakeAudioBtn("▶ Empty Click", () => wpn.audioEmptyClick));
                    btnRow.Add(MakeAudioBtn("▶ Equip", () => wpn.audioEquip));

                    var stopBtn = new Button { text = "■ Stop", style = { height = 24, width = 55, marginRight = 4, marginBottom = 4, backgroundColor = new StyleColor(new Color(0.5f, 0.2f, 0.2f)) } };
                    stopBtn.clicked += () => StopAllClipsPreview();
                    btnRow.Add(stopBtn);

                    audioSection.Add(btnRow);
                    _inspectorContainer.Add(audioSection);
                }

                _inspectorContainer.Add(inspectorElement);
                UpdatePreview();
                break;
            }
        }
    }

    private void BuildEnemyInspector(EnemyEntry enemy)
    {
        _inspectorContainer.Clear();
        if (enemy == null || _enemyDatabase == null) return;

        var scroll = new ScrollView();
        scroll.style.flexGrow = 1;

        VisualElement CreateHeader(string title)
        {
            var h = new Label(title);
            h.AddToClassList("section-header");
            return h;
        }

        // --- GENERAL & VISUALS ---
        scroll.Add(CreateHeader("General & Visuals"));

        var nameField = new TextField("Enemy Name") { value = enemy.enemyName };
        nameField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Enemy Name");
            enemy.enemyName = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            _itemListView.Rebuild();
            UpdatePreview();
        });
        scroll.Add(nameField);

        var prefabField = new ObjectField("Prefab")
        {
            objectType = typeof(Transform),
            value = enemy.prefab
        };
        prefabField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Enemy Prefab");
            enemy.prefab = evt.newValue as Transform;
            EditorUtility.SetDirty(_enemyDatabase);
            UpdatePreview();
        });
        scroll.Add(prefabField);

        Slider dmgReductionSlider = null;

        var categoryField = new EnumField("Category", enemy.category);
        categoryField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Enemy Category");
            enemy.category = (EnemyCategory)evt.newValue;
            if (enemy.category == EnemyCategory.Boss && enemy.damageReduction == 0f)
            {
                enemy.damageReduction = 40f;
                if (dmgReductionSlider != null) dmgReductionSlider.value = 40f;
            }
            else if (enemy.category == EnemyCategory.Elite && enemy.damageReduction == 0f)
            {
                enemy.damageReduction = 20f;
                if (dmgReductionSlider != null) dmgReductionSlider.value = 20f;
            }
            EditorUtility.SetDirty(_enemyDatabase);
            _itemListView.RefreshItems();
            UpdatePreview();
        });
        scroll.Add(categoryField);

        var isGroundField = new Toggle("Is Ground Enemy") { value = enemy.isGroundEnemy };
        isGroundField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Ground Enemy");
            enemy.isGroundEnemy = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(isGroundField);

        var groundYField = new FloatField("Ground Y Position") { value = enemy.groundYPosition };
        groundYField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Ground Y");
            enemy.groundYPosition = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(groundYField);

        // --- SPAWN RULES ---
        scroll.Add(CreateHeader("Spawn Rules"));

        var minLevelField = new IntegerField("Min Spawn Level") { value = enemy.minSpawnLevel };
        minLevelField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Min Level");
            enemy.minSpawnLevel = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            UpdatePreview();
        });
        scroll.Add(minLevelField);

        var maxLevelField = new IntegerField("Max Spawn Level") { value = enemy.maxSpawnLevel };
        maxLevelField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Max Level");
            enemy.maxSpawnLevel = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            UpdatePreview();
        });
        scroll.Add(maxLevelField);

        var bossLevelField = new IntegerField("Boss Target Level") { value = enemy.bossTargetLevel };
        bossLevelField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Boss Target Level");
            enemy.bossTargetLevel = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(bossLevelField);

        // --- CHASE SETTINGS ---
        scroll.Add(CreateHeader("Chase Settings"));

        var alwaysChaseField = new Toggle("Always Chase Player") { value = enemy.alwaysChasePlayer };
        alwaysChaseField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Always Chase");
            enemy.alwaysChasePlayer = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(alwaysChaseField);

        var chaseChanceSlider = new Slider("Chase Chance (%)", 0f, 100f) { value = enemy.chaseChance, showInputField = true };
        chaseChanceSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Chase Chance");
            enemy.chaseChance = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(chaseChanceSlider);

        // --- STATS ---
        scroll.Add(CreateHeader("Combat Stats"));

        var hpField = new FloatField("Max Health") { value = enemy.maxHealth };
        hpField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Health");
            enemy.maxHealth = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            UpdatePreview();
        });
        scroll.Add(hpField);

        var speedField = new FloatField("Move Speed") { value = enemy.moveSpeed };
        speedField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Speed");
            enemy.moveSpeed = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            UpdatePreview();
        });
        scroll.Add(speedField);

        var dmgField = new FloatField("Damage") { value = enemy.damage };
        dmgField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Damage");
            enemy.damage = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            UpdatePreview();
        });
        scroll.Add(dmgField);

        dmgReductionSlider = new Slider("Damage Reduction (%)", 0f, 100f) { value = enemy.damageReduction, showInputField = true };
        dmgReductionSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Damage Reduction");
            enemy.damageReduction = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            UpdatePreview();
        });
        scroll.Add(dmgReductionSlider);

        var deathDurationField = new FloatField("Death Duration (s)") { value = enemy.deathDuration };
        deathDurationField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Death Duration");
            enemy.deathDuration = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(deathDurationField);

        // --- VFX & COMBAT EFFECTS ---
        scroll.Add(CreateHeader("VFX & Combat Effects"));

        var deathVfxField = new ObjectField("Death VFX (Splash)")
        {
            objectType = typeof(GameObject),
            value = enemy.deathVFX
        };
        deathVfxField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Death VFX");
            enemy.deathVFX = evt.newValue as GameObject;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(deathVfxField);

        var deathVariantField = new ObjectField("Death VFX Variant (Optional)")
        {
            objectType = typeof(GameObject),
            value = enemy.deathVFX_Variant
        };
        deathVariantField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Death VFX Variant");
            enemy.deathVFX_Variant = evt.newValue as GameObject;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(deathVariantField);

        var hitVfxField = new ObjectField("Hit VFX")
        {
            objectType = typeof(GameObject),
            value = enemy.hitVFX
        };
        hitVfxField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Hit VFX");
            enemy.hitVFX = evt.newValue as GameObject;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(hitVfxField);

        var deathVfxLifetimeField = new FloatField("Death VFX Lifetime (s)") { value = enemy.deathVFXLifetime > 0f ? enemy.deathVFXLifetime : 2f };
        deathVfxLifetimeField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Death VFX Lifetime");
            enemy.deathVFXLifetime = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(deathVfxLifetimeField);

        var hitVfxLifetimeField = new FloatField("Hit VFX Lifetime (s)") { value = enemy.hitVFXLifetime > 0f ? enemy.hitVFXLifetime : 1f };
        hitVfxLifetimeField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Hit VFX Lifetime");
            enemy.hitVFXLifetime = evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
        });
        scroll.Add(hitVfxLifetimeField);

        // --- BOSS MINIONS SECTION ---
        var minionsSection = new VisualElement();
        minionsSection.name = "minionsSection";
        scroll.Add(minionsSection);

        void RefreshMinionsUI()
        {
            minionsSection.Clear();
            bool isBoss = enemy.category == EnemyCategory.Boss;
            bossLevelField.style.display = isBoss ? DisplayStyle.Flex : DisplayStyle.None;

            if (!isBoss) return;

            // --- BOSS SPAWN CINEMATIC FX SECTION ---
            minionsSection.Add(CreateHeader("Boss Spawn Cinematic FX (Entrance)"));

            var roarAudioField = new ObjectField("Boss Roar Audio Clip")
            {
                objectType = typeof(AudioClip),
                value = enemy.bossSpawnRoarClip
            };
            roarAudioField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Change Boss Roar Audio");
                enemy.bossSpawnRoarClip = evt.newValue as AudioClip;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(roarAudioField);

            var roarAnimTriggerField = new TextField("Roar Animation Trigger")
            {
                value = string.IsNullOrEmpty(enemy.bossRoarAnimationTrigger) ? "Roar" : enemy.bossRoarAnimationTrigger
            };
            roarAnimTriggerField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Change Roar Trigger");
                enemy.bossRoarAnimationTrigger = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(roarAnimTriggerField);

            var roarAnimDurationField = new FloatField("Roar Animation Duration (s)")
            {
                value = enemy.bossRoarAnimationDuration > 0f ? enemy.bossRoarAnimationDuration : 1.5f
            };
            roarAnimDurationField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Change Roar Duration");
                enemy.bossRoarAnimationDuration = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(roarAnimDurationField);

            var pauseDuringRoarToggle = new Toggle("Pause Movement While Roaring")
            {
                value = enemy.pauseMovementDuringRoar
            };
            pauseDuringRoarToggle.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Toggle Pause Movement During Roar");
                enemy.pauseMovementDuringRoar = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(pauseDuringRoarToggle);

            var camShakeToggle = new Toggle("Camera Shake on Entrance") { value = enemy.enableSpawnCameraShake };
            camShakeToggle.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Toggle Boss Camera Shake");
                enemy.enableSpawnCameraShake = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(camShakeToggle);

            var shakeIntensitySlider = new Slider("Shake Intensity", 0.05f, 2.0f)
            {
                value = enemy.spawnCameraShakeIntensity > 0f ? enemy.spawnCameraShakeIntensity : 0.6f,
                showInputField = true
            };
            shakeIntensitySlider.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Change Shake Intensity");
                enemy.spawnCameraShakeIntensity = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(shakeIntensitySlider);

            var shakeDurationSlider = new Slider("Shake Duration (s)", 0.1f, 3.0f)
            {
                value = enemy.spawnCameraShakeDuration > 0f ? enemy.spawnCameraShakeDuration : 0.8f,
                showInputField = true
            };
            shakeDurationSlider.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Change Shake Duration");
                enemy.spawnCameraShakeDuration = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(shakeDurationSlider);

            var hapticsToggle = new Toggle("Haptic Vibration on Entrance") { value = enemy.enableSpawnHaptics };
            hapticsToggle.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Toggle Boss Haptics");
                enemy.enableSpawnHaptics = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(hapticsToggle);

            var phase3RoarToggle = new Toggle("Play Roar on Phase 3 (Both Legs Broken)") { value = enemy.playRoarOnPhase3 };
            phase3RoarToggle.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Toggle Phase 3 Roar");
                enemy.playRoarOnPhase3 = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(phase3RoarToggle);

            var previewFxBtn = new Button { text = "▶ Preview Camera Shake & Roar FX", style = { height = 24, marginTop = 6, marginBottom = 10 } };
            previewFxBtn.clicked += () =>
            {
                if (Application.isPlaying)
                {
                    CameraControl.CameraShake.ShakeCamera(enemy.spawnCameraShakeDuration > 0f ? enemy.spawnCameraShakeDuration : 0.8f, enemy.spawnCameraShakeIntensity > 0f ? enemy.spawnCameraShakeIntensity : 0.6f);
                    if (enemy.enableSpawnHaptics) EndlessRunner.Core.HapticFeedbackManager.TriggerHeavyImpact();
                    if (enemy.bossSpawnRoarClip != null && EndlessRunner.Audio.AudioManager.Instance != null)
                    {
                        EndlessRunner.Audio.AudioManager.Instance.PlaySFX(enemy.bossSpawnRoarClip);
                    }
                }
                else
                {
                    EditorUtility.DisplayDialog("Preview Boss Cinematic FX", "Please enter Play Mode to preview live camera shake, audio, and haptics.", "OK");
                }
            };
            minionsSection.Add(previewFxBtn);

            minionsSection.Add(CreateHeader("Boss Minions Configuration"));

            var canSpawnMinionsToggle = new Toggle("Can Spawn Minions") { value = enemy.canSpawnMinions };
            canSpawnMinionsToggle.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Toggle Can Spawn Minions");
                enemy.canSpawnMinions = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(canSpawnMinionsToggle);

            var spawnIntervalField = new FloatField("Spawn Interval (s)") { value = enemy.minionSpawnInterval };
            spawnIntervalField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_enemyDatabase, "Change Minion Interval");
                enemy.minionSpawnInterval = evt.newValue;
                EditorUtility.SetDirty(_enemyDatabase);
            });
            minionsSection.Add(spawnIntervalField);

            // Quick Minion Assigner UI
            var assignContainer = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 8, marginBottom = 8, alignItems = Align.Center } };
            
            var candidateEnemies = _enemyDatabase.enemyTypes.Where(e => e != enemy && e.category != EnemyCategory.Boss).ToList();
            if (candidateEnemies.Count == 0)
            {
                candidateEnemies = _enemyDatabase.enemyTypes.Where(e => e != enemy).ToList();
            }

            List<string> candidateNames = candidateEnemies.Select(e => string.IsNullOrEmpty(e.enemyName) ? "Unnamed" : $"{e.enemyName} [{e.category}]").ToList();
            if (candidateNames.Count == 0)
            {
                candidateNames.Add("(No available enemies)");
            }

            var enemyDropdown = new DropdownField("Add Minion From", candidateNames, 0);
            enemyDropdown.style.flexGrow = 1;
            assignContainer.Add(enemyDropdown);

            var addMinionBtn = new Button { text = "+ Add Minion", style = { height = 24, marginLeft = 6 } };
            addMinionBtn.clicked += () =>
            {
                if (candidateEnemies.Count > 0 && enemyDropdown.index >= 0 && enemyDropdown.index < candidateEnemies.Count)
                {
                    var chosen = candidateEnemies[enemyDropdown.index];
                    Undo.RecordObject(_enemyDatabase, "Add Boss Minion");
                    if (enemy.minionTypes == null) enemy.minionTypes = new List<EnemyEntry>();
                    enemy.minionTypes.Add(chosen.Clone());
                    enemy.canSpawnMinions = true;
                    canSpawnMinionsToggle.value = true;
                    EditorUtility.SetDirty(_enemyDatabase);
                    RefreshMinionsUI();
                }
            };
            assignContainer.Add(addMinionBtn);
            minionsSection.Add(assignContainer);

            // Minions Cards List
            var minionsListContainer = new VisualElement { style = { marginTop = 4 } };
            if (enemy.minionTypes != null && enemy.minionTypes.Count > 0)
            {
                for (int mIdx = 0; mIdx < enemy.minionTypes.Count; mIdx++)
                {
                    int indexCapture = mIdx;
                    var minion = enemy.minionTypes[mIdx];

                    var card = new VisualElement();
                    card.AddToClassList("minion-card");

                    var info = new VisualElement();
                    info.AddToClassList("minion-info");

                    var nameLbl = new Label($"{minion.enemyName}  [{minion.category}]");
                    nameLbl.AddToClassList("minion-name");

                    var statsLbl = new Label($"HP: {minion.maxHealth} | SPD: {minion.moveSpeed} | DMG: {minion.damage}");
                    statsLbl.AddToClassList("minion-stats");

                    info.Add(nameLbl);
                    info.Add(statsLbl);

                    var removeBtn = new Button { text = "✖ Remove", style = { height = 22, backgroundColor = new StyleColor(new Color(0.6f, 0.2f, 0.2f)) } };
                    removeBtn.clicked += () =>
                    {
                        Undo.RecordObject(_enemyDatabase, "Remove Boss Minion");
                        enemy.minionTypes.RemoveAt(indexCapture);
                        EditorUtility.SetDirty(_enemyDatabase);
                        RefreshMinionsUI();
                    };

                    card.Add(info);
                    card.Add(removeBtn);
                    minionsListContainer.Add(card);
                }
            }
            else
            {
                var noMinionsLbl = new Label("No minions assigned yet. Use the dropdown above to add minions.") { style = { color = new StyleColor(Color.gray), unityFontStyleAndWeight = FontStyle.Italic, marginTop = 4 } };
                minionsListContainer.Add(noMinionsLbl);
            }
            minionsSection.Add(minionsListContainer);
        }

        categoryField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(_enemyDatabase, "Change Category");
            enemy.category = (EnemyCategory)evt.newValue;
            EditorUtility.SetDirty(_enemyDatabase);
            _itemListView.Rebuild();
            UpdatePreview();
            RefreshMinionsUI();
        });

        RefreshMinionsUI();
        _inspectorContainer.Add(scroll);
    }

    private void BuildAudioInspector(AudioDatabase audioDb)
    {
        _inspectorContainer.Clear();
        if (audioDb == null) return;

        var scroll = new ScrollView();
        scroll.style.flexGrow = 1;

        VisualElement CreateHeader(string title)
        {
            var h = new Label(title);
            h.AddToClassList("section-header");
            return h;
        }

        VisualElement CreateAudioClipRow(string labelText, AudioClip initialClip, System.Action<AudioClip> onClipChanged)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginBottom = 4 } };
            var objField = new ObjectField(labelText)
            {
                objectType = typeof(AudioClip),
                value = initialClip
            };
            objField.style.flexGrow = 1;
            objField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(audioDb, $"Change {labelText}");
                onClipChanged(evt.newValue as AudioClip);
                EditorUtility.SetDirty(audioDb);
            });
            row.Add(objField);

            var playBtn = new Button { text = "▶ Play", style = { width = 55, height = 22, marginLeft = 4, backgroundColor = new StyleColor(new Color(0.18f, 0.45f, 0.25f)) } };
            playBtn.clicked += () =>
            {
                AudioClip clip = objField.value as AudioClip;
                if (clip != null) PlayClipPreview(clip);
            };
            row.Add(playBtn);

            var stopBtn = new Button { text = "■ Stop", style = { width = 55, height = 22, marginLeft = 2, backgroundColor = new StyleColor(new Color(0.5f, 0.2f, 0.2f)) } };
            stopBtn.clicked += () => StopAllClipsPreview();
            row.Add(stopBtn);

            return row;
        }

        // --- MASTER VOLUMES ---
        scroll.Add(CreateHeader("Master Volume Mixers"));

        var masterSlider = new Slider("Master Volume", 0f, 1f) { value = audioDb.masterVolume, showInputField = true };
        masterSlider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Master Volume");
            audioDb.masterVolume = evt.newValue;
            EditorUtility.SetDirty(audioDb);
            if (Application.isPlaying && AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(evt.newValue);
            UpdatePreview();
        });
        scroll.Add(masterSlider);

        var musicSlider = new Slider("Music Master Volume", 0f, 1f) { value = audioDb.musicVolume, showInputField = true };
        musicSlider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Music Volume");
            audioDb.musicVolume = evt.newValue;
            EditorUtility.SetDirty(audioDb);
            if (Application.isPlaying && AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(evt.newValue);
            UpdatePreview();
        });
        scroll.Add(musicSlider);

        var sfxSlider = new Slider("SFX Master Volume", 0f, 1f) { value = audioDb.sfxVolume, showInputField = true };
        sfxSlider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "SFX Volume");
            audioDb.sfxVolume = evt.newValue;
            EditorUtility.SetDirty(audioDb);
            if (Application.isPlaying && AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(evt.newValue);
            UpdatePreview();
        });
        scroll.Add(sfxSlider);

        var l0Slider = new Slider("Layer 0 (Base) Volume", 0f, 1f) { value = audioDb.layer0Volume, showInputField = true };
        l0Slider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Layer 0 Volume");
            audioDb.layer0Volume = evt.newValue;
            EditorUtility.SetDirty(audioDb);
            if (Application.isPlaying && AudioManager.Instance != null) AudioManager.Instance.SetLayer0Volume(evt.newValue);
        });
        scroll.Add(l0Slider);

        var l1Slider = new Slider("Layer 1 (Battle) Volume", 0f, 1f) { value = audioDb.layer1Volume, showInputField = true };
        l1Slider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Layer 1 Volume");
            audioDb.layer1Volume = evt.newValue;
            EditorUtility.SetDirty(audioDb);
            if (Application.isPlaying && AudioManager.Instance != null) AudioManager.Instance.SetLayer1Volume(evt.newValue);
        });
        scroll.Add(l1Slider);

        // --- PERIMETER BREACH MUSIC ---
        scroll.Add(CreateHeader("Perimeter Breach Dynamic Music"));

        scroll.Add(CreateAudioClipRow("Layer 0 (Ambient Loop)", audioDb.perimeterBreachLayer0, c => audioDb.perimeterBreachLayer0 = c));
        scroll.Add(CreateAudioClipRow("Layer 1 (Battle Loop)", audioDb.perimeterBreachLayer1, c => audioDb.perimeterBreachLayer1 = c));

        var duckSlider = new Slider("Card Popup Duck Volume", 0.05f, 0.8f) { value = audioDb.cardPopupDuckVolume, showInputField = true };
        duckSlider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Duck Volume");
            audioDb.cardPopupDuckVolume = evt.newValue;
            EditorUtility.SetDirty(audioDb);
        });
        scroll.Add(duckSlider);

        var cardPitchSlider = new Slider("Card Popup Slow Pitch", 0.7f, 1.0f) { value = audioDb.cardPopupSlowPitch, showInputField = true };
        cardPitchSlider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Card Popup Pitch");
            audioDb.cardPopupSlowPitch = evt.newValue;
            EditorUtility.SetDirty(audioDb);
        });
        scroll.Add(cardPitchSlider);

        var slowPitchSlider = new Slider("Weapon Wheel Slow Pitch", 0.2f, 0.9f) { value = audioDb.weaponWheelSlowPitch, showInputField = true };
        slowPitchSlider.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Slow Pitch");
            audioDb.weaponWheelSlowPitch = evt.newValue;
            EditorUtility.SetDirty(audioDb);
        });
        scroll.Add(slowPitchSlider);

        var fadeSpeedField = new FloatField("Music Fade Speed") { value = audioDb.musicFadeSpeed };
        fadeSpeedField.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Fade Speed");
            audioDb.musicFadeSpeed = Mathf.Max(0.5f, evt.newValue);
            EditorUtility.SetDirty(audioDb);
        });
        scroll.Add(fadeSpeedField);

        var pitchSpeedField = new FloatField("Pitch Smooth Speed") { value = audioDb.pitchSmoothSpeed };
        pitchSpeedField.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Pitch Speed");
            audioDb.pitchSmoothSpeed = Mathf.Max(0.5f, evt.newValue);
            EditorUtility.SetDirty(audioDb);
        });
        scroll.Add(pitchSpeedField);

        var graceField = new FloatField("Battle Music Grace Period (s)") { value = audioDb.battleGracePeriod };
        graceField.RegisterValueChangedCallback(evt => {
            Undo.RecordObject(audioDb, "Grace Period");
            audioDb.battleGracePeriod = Mathf.Max(0f, evt.newValue);
            EditorUtility.SetDirty(audioDb);
        });
        scroll.Add(graceField);

        // --- UI SOUNDS ---
        scroll.Add(CreateHeader("UI Sound Effects"));
        scroll.Add(CreateAudioClipRow("Card Popup", audioDb.cardPopupSound, c => audioDb.cardPopupSound = c));
        scroll.Add(CreateAudioClipRow("Card Click / Select", audioDb.cardClickSound, c => audioDb.cardClickSound = c));
        scroll.Add(CreateAudioClipRow("Card Swipe Confirm", audioDb.cardSwipeConfirmSound, c => audioDb.cardSwipeConfirmSound = c));
        scroll.Add(CreateAudioClipRow("Button Click", audioDb.buttonClickSound, c => audioDb.buttonClickSound = c));
        scroll.Add(CreateAudioClipRow("Level Up Banner", audioDb.levelUpBannerSound, c => audioDb.levelUpBannerSound = c));
        scroll.Add(CreateAudioClipRow("Weapon Wheel Open", audioDb.weaponWheelOpenSound, c => audioDb.weaponWheelOpenSound = c));
        scroll.Add(CreateAudioClipRow("Weapon Wheel Close", audioDb.weaponWheelCloseSound, c => audioDb.weaponWheelCloseSound = c));
        scroll.Add(CreateAudioClipRow("Weapon Wheel Select", audioDb.weaponWheelSelectSound, c => audioDb.weaponWheelSelectSound = c));

        // --- LOOT & PICKUP SOUNDS ---
        scroll.Add(CreateHeader("Loot & Drop Pickup Sound Effects"));
        scroll.Add(CreateAudioClipRow("Ammo Box Pickup", audioDb.ammoPickupSound, c => audioDb.ammoPickupSound = c));
        scroll.Add(CreateAudioClipRow("Weapon Drop Pickup", audioDb.weaponPickupSound, c => audioDb.weaponPickupSound = c));
        scroll.Add(CreateAudioClipRow("Health Pack Pickup", audioDb.healthPickupSound, c => audioDb.healthPickupSound = c));
        scroll.Add(CreateAudioClipRow("Armor Pack Pickup", audioDb.armorPickupSound, c => audioDb.armorPickupSound = c));

        // --- WEAPONS SOUNDS ---
        scroll.Add(CreateHeader("Weapon Sound Profiles"));
        if (audioDb.weaponProfiles != null)
        {
            for (int w = 0; w < audioDb.weaponProfiles.Count; w++)
            {
                var profile = audioDb.weaponProfiles[w];
                if (profile == null) continue;

                var wpnBox = new VisualElement { style = { backgroundColor = new StyleColor(new Color(0.18f, 0.18f, 0.22f)), paddingLeft = 8, paddingRight = 8, paddingTop = 6, paddingBottom = 6, marginBottom = 6, borderTopLeftRadius = 4, borderTopRightRadius = 4, borderBottomLeftRadius = 4, borderBottomRightRadius = 4 } };
                var wpnHeader = new Label($"{profile.displayName} (ID: {profile.weaponID})") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } };
                wpnBox.Add(wpnHeader);

                AudioClip fireClip = (profile.fireClips != null && profile.fireClips.Length > 0) ? profile.fireClips[0] : null;
                wpnBox.Add(CreateAudioClipRow("Single Fire Sound", fireClip, c => {
                    profile.fireClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0];
                }));
                wpnBox.Add(CreateAudioClipRow("Auto Fire Sound", profile.autoFireClip, c => profile.autoFireClip = c));
                wpnBox.Add(CreateAudioClipRow("Reload Sound", profile.reloadClip, c => profile.reloadClip = c));
                wpnBox.Add(CreateAudioClipRow("Mag Out Sound", profile.magOutClip, c => profile.magOutClip = c));
                wpnBox.Add(CreateAudioClipRow("Mag In Sound", profile.magInClip, c => profile.magInClip = c));
                wpnBox.Add(CreateAudioClipRow("Empty Click Sound", profile.emptyClickClip, c => profile.emptyClickClip = c));
                wpnBox.Add(CreateAudioClipRow("Equip Sound", profile.equipClip, c => profile.equipClip = c));

                var wpnVolSlider = new Slider("Weapon Volume", 0f, 1f) { value = profile.volume, showInputField = true };
                wpnVolSlider.RegisterValueChangedCallback(evt => {
                    profile.volume = evt.newValue;
                    EditorUtility.SetDirty(audioDb);
                });
                wpnBox.Add(wpnVolSlider);

                scroll.Add(wpnBox);
            }
        }

        // --- BOSS SOUNDS ---
        scroll.Add(CreateHeader("Boss Sound Effects"));
        scroll.Add(CreateAudioClipRow("Boss Roar (Spawn / Fight Start)", audioDb.bossRoarClip, c => audioDb.bossRoarClip = c));
        scroll.Add(CreateAudioClipRow("Boss Spit / Attack", audioDb.bossSpitClip, c => audioDb.bossSpitClip = c));
        scroll.Add(CreateAudioClipRow("Boss Hurt / Hit", audioDb.bossHurtClip, c => audioDb.bossHurtClip = c));
        scroll.Add(CreateAudioClipRow("Boss Death / Defeat", audioDb.bossDeathClip, c => audioDb.bossDeathClip = c));
        scroll.Add(CreateAudioClipRow("Boss Phase Change", audioDb.bossPhaseChangeClip, c => audioDb.bossPhaseChangeClip = c));

        // --- BUG & MINION SOUNDS ---
        scroll.Add(CreateHeader("Bug & Minion Sound Effects"));
        AudioClip bugHurt = (audioDb.bugHurtClips != null && audioDb.bugHurtClips.Length > 0) ? audioDb.bugHurtClips[0] : null;
        scroll.Add(CreateAudioClipRow("Bug Hurt / Hit", bugHurt, c => audioDb.bugHurtClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0]));

        AudioClip bugDeath = (audioDb.bugDeathClips != null && audioDb.bugDeathClips.Length > 0) ? audioDb.bugDeathClips[0] : null;
        scroll.Add(CreateAudioClipRow("Bug Death", bugDeath, c => audioDb.bugDeathClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0]));

        AudioClip bugAttack = (audioDb.bugAttackClips != null && audioDb.bugAttackClips.Length > 0) ? audioDb.bugAttackClips[0] : null;
        scroll.Add(CreateAudioClipRow("Bug Attack", bugAttack, c => audioDb.bugAttackClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0]));

        AudioClip bugSkitter = (audioDb.bugSkitterClips != null && audioDb.bugSkitterClips.Length > 0) ? audioDb.bugSkitterClips[0] : null;
        scroll.Add(CreateAudioClipRow("Bug Skitter / Spawn", bugSkitter, c => audioDb.bugSkitterClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0]));

        // --- IMPACT SOUNDS ---
        scroll.Add(CreateHeader("Impact & Damage Sound Effects"));
        AudioClip hitFlesh = (audioDb.bulletHitFleshClips != null && audioDb.bulletHitFleshClips.Length > 0) ? audioDb.bulletHitFleshClips[0] : null;
        scroll.Add(CreateAudioClipRow("Bullet Hit Flesh", hitFlesh, c => audioDb.bulletHitFleshClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0]));

        AudioClip hitSurface = (audioDb.bulletHitSurfaceClips != null && audioDb.bulletHitSurfaceClips.Length > 0) ? audioDb.bulletHitSurfaceClips[0] : null;
        scroll.Add(CreateAudioClipRow("Bullet Hit Surface", hitSurface, c => audioDb.bulletHitSurfaceClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0]));

        AudioClip playerHurt = (audioDb.playerHurtClips != null && audioDb.playerHurtClips.Length > 0) ? audioDb.playerHurtClips[0] : null;
        scroll.Add(CreateAudioClipRow("Player Hurt", playerHurt, c => audioDb.playerHurtClips = (c != null) ? new AudioClip[] { c } : new AudioClip[0]));

        scroll.Add(CreateAudioClipRow("Player Death", audioDb.playerDeathClip, c => audioDb.playerDeathClip = c));

        _inspectorContainer.Add(scroll);
    }

    private void BuildDamageNumberInspector(DamageNumberSettings settings)
    {
        _inspectorContainer.Clear();
        if (settings == null) return;

        var scroll = new ScrollView();
        scroll.style.flexGrow = 1;

        VisualElement CreateHeader(string title)
        {
            var h = new Label(title);
            h.AddToClassList("section-header");
            return h;
        }

        // --- FONT & BASE SIZE ---
        scroll.Add(CreateHeader("Font & Base Size"));

        var fontField = new ObjectField("Custom Font Asset")
        {
            objectType = typeof(TMP_FontAsset),
            value = settings.customFont
        };
        fontField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Change Font");
            settings.customFont = evt.newValue as TMP_FontAsset;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(fontField);

        var fontSlider = new Slider("Base Font Size", 2f, 12f) { value = settings.baseFontSize, showInputField = true };
        fontSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Base Font Size");
            settings.baseFontSize = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(fontSlider);

        // --- POSITION & OFFSETS ---
        scroll.Add(CreateHeader("Position & Worldspace Offsets"));

        var headOffsetSlider = new Slider("Enemy Head Height Offset", 0.2f, 4.0f) { value = settings.enemyHeadHeightOffset, showInputField = true };
        headOffsetSlider.tooltip = "Vertical height (in meters) above regular enemy / minion pivot to spawn floating damage text.";
        headOffsetSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Enemy Head Offset");
            settings.enemyHeadHeightOffset = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(headOffsetSlider);

        var bossCamOffsetSlider = new Slider("Boss Camera Distance Offset", 0.05f, 1.0f) { value = settings.bossCameraOffset, showInputField = true };
        bossCamOffsetSlider.tooltip = "Offset distance towards camera from boss hit point, preventing numbers from clipping inside 3D mesh.";
        bossCamOffsetSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Camera Offset");
            settings.bossCameraOffset = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossCamOffsetSlider);

        var bossVertOffsetSlider = new Slider("Boss Vertical Hit Lift", 0.0f, 1.0f) { value = settings.bossVerticalOffset, showInputField = true };
        bossVertOffsetSlider.tooltip = "Vertical upward lift applied to the impact point on the boss.";
        bossVertOffsetSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Vertical Offset");
            settings.bossVerticalOffset = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(bossVertOffsetSlider);

        var spreadSlider = new Slider("Fanning Spread Radius", 0.0f, 0.8f) { value = settings.randomSpreadRadius, showInputField = true };
        spreadSlider.tooltip = "Random fanning spread so consecutive auto-fire bullets and shotgun pellets do not stack on top of each other.";
        spreadSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Spread Radius");
            settings.randomSpreadRadius = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(spreadSlider);

        // --- SCALE MULTIPLIERS ---
        scroll.Add(CreateHeader("Scale Multipliers by Part & Target"));

        var normalScaleSlider = new Slider("Normal Enemy Hit Scale", 0.5f, 2.5f) { value = settings.normalScale, showInputField = true };
        normalScaleSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Normal Scale");
            settings.normalScale = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(normalScaleSlider);

        var bossHeadScaleSlider = new Slider("Boss Head / Crit Scale", 0.5f, 3.0f) { value = settings.bossHeadScale, showInputField = true };
        bossHeadScaleSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Head Scale");
            settings.bossHeadScale = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossHeadScaleSlider);

        var bossLegScaleSlider = new Slider("Boss Leg Hit Scale", 0.5f, 2.5f) { value = settings.bossLegScale, showInputField = true };
        bossLegScaleSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Leg Scale");
            settings.bossLegScale = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossLegScaleSlider);

        var bossGeneralScaleSlider = new Slider("Boss Body Hit Scale", 0.5f, 2.5f) { value = settings.bossGeneralScale, showInputField = true };
        bossGeneralScaleSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss General Scale");
            settings.bossGeneralScale = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossGeneralScaleSlider);

        var bossBrokenScaleSlider = new Slider("Boss Broken Part Scale", 0.5f, 2.0f) { value = settings.bossBrokenScale, showInputField = true };
        bossBrokenScaleSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Broken Scale");
            settings.bossBrokenScale = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossBrokenScaleSlider);

        var critScaleSlider = new Slider("Crit Hit Scale", 0.5f, 3.0f) { value = settings.critScale, showInputField = true };
        critScaleSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Crit Scale");
            settings.critScale = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(critScaleSlider);

        // --- ANIMATION & MOTION ---
        scroll.Add(CreateHeader("Animation & Floating Motion"));

        var floatSpdSlider = new Slider("Float Upward Speed", 0.5f, 5.0f) { value = settings.floatUpSpeed, showInputField = true };
        floatSpdSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Float Speed");
            settings.floatUpSpeed = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(floatSpdSlider);

        var driftSpdSlider = new Slider("Drift Speed", 0.0f, 2.0f) { value = settings.driftSpeed, showInputField = true };
        driftSpdSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Drift Speed");
            settings.driftSpeed = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(driftSpdSlider);

        var durationSlider = new Slider("Lifetime Duration (s)", 0.3f, 2.0f) { value = settings.duration, showInputField = true };
        durationSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Duration");
            settings.duration = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(durationSlider);

        // --- COLOR PALETTE ---
        scroll.Add(CreateHeader("Color Palette"));

        var normalColorField = new ColorField("Normal Enemy Hit Color") { value = settings.normalColor };
        normalColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Normal Color");
            settings.normalColor = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(normalColorField);

        var bossHeadColorField = new ColorField("Boss Head / Crit Color") { value = settings.bossHeadColor };
        bossHeadColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Head Color");
            settings.bossHeadColor = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossHeadColorField);

        var bossLegColorField = new ColorField("Boss Leg Color") { value = settings.bossLegColor };
        bossLegColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Leg Color");
            settings.bossLegColor = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossLegColorField);

        var bossGeneralColorField = new ColorField("Boss Body Color") { value = settings.bossGeneralColor };
        bossGeneralColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss General Color");
            settings.bossGeneralColor = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossGeneralColorField);

        var bossBrokenColorField = new ColorField("Boss Broken Part Color") { value = settings.bossBrokenColor };
        bossBrokenColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Boss Broken Color");
            settings.bossBrokenColor = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(bossBrokenColorField);

        var critColorField = new ColorField("Crit Hit Color (Purple)") { value = settings.critColor };
        critColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Crit Color");
            settings.critColor = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(critColorField);

        _inspectorContainer.Add(scroll);
    }

    private void BuildBuffModalInspector(BuffModalSettings settings)
    {
        _inspectorContainer.Clear();
        if (settings == null) return;

        var scroll = new ScrollView();
        scroll.style.flexGrow = 1;

        VisualElement CreateHeader(string title)
        {
            var h = new Label(title);
            h.AddToClassList("section-header");
            return h;
        }

        // --- CHASSIS & DIALOG DIMENSIONS ---
        scroll.Add(CreateHeader("Chassis & Dialog Dimensions"));

        var widthSlider = new Slider("Dialog Width", 700f, 1000f) { value = settings.dialogWidth, showInputField = true };
        widthSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Dialog Width");
            settings.dialogWidth = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(widthSlider);

        var heightSlider = new Slider("Dialog Height", 1100f, 1600f) { value = settings.dialogHeight, showInputField = true };
        heightSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Dialog Height");
            settings.dialogHeight = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(heightSlider);

        var frameBorderColorField = new ColorField("Hologram Border Glow") { value = settings.frameBorderColor };
        frameBorderColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Border Glow Color");
            settings.frameBorderColor = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(frameBorderColorField);

        var frameBgColorField = new ColorField("Tablet Background Color") { value = settings.frameBackgroundColor };
        frameBgColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Frame Background Color");
            settings.frameBackgroundColor = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(frameBgColorField);

        var frameBgSpriteField = new ObjectField("Tablet Frame Background (Sliced)")
        {
            objectType = typeof(Sprite),
            value = settings.frameBackgroundSprite
        };
        frameBgSpriteField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Frame Background Sprite");
            settings.frameBackgroundSprite = evt.newValue as Sprite;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(frameBgSpriteField);

        var closeBtnSpriteField = new ObjectField("Close 'X' Button Sprite")
        {
            objectType = typeof(Sprite),
            value = settings.closeButtonSprite
        };
        closeBtnSpriteField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Close Button Sprite");
            settings.closeButtonSprite = evt.newValue as Sprite;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(closeBtnSpriteField);

        // --- CORE STAT ICONS & PALETTE ---
        scroll.Add(CreateHeader("Core Stat Icons & Neon Palette"));

        void AddStatRow(string statName, Sprite iconVal, Color colorVal, System.Action<Sprite> onIconChange, System.Action<Color> onColorChange)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween, marginBottom = 4 } };
            
            var iconField = new ObjectField(statName + " Icon")
            {
                objectType = typeof(Sprite),
                value = iconVal,
                style = { flexGrow = 1, marginRight = 8 }
            };
            iconField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(settings, statName + " Icon");
                onIconChange(evt.newValue as Sprite);
                EditorUtility.SetDirty(settings);
                UpdatePreview();
            });
            row.Add(iconField);

            var colorField = new ColorField { value = colorVal, style = { width = 90 } };
            colorField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(settings, statName + " Color");
                onColorChange(evt.newValue);
                EditorUtility.SetDirty(settings);
                UpdatePreview();
            });
            row.Add(colorField);

            scroll.Add(row);
        }

        AddStatRow("Max HP", settings.hpIcon, settings.hpColor, s => settings.hpIcon = s, c => settings.hpColor = c);
        AddStatRow("Damage", settings.damageIcon, settings.damageColor, s => settings.damageIcon = s, c => settings.damageColor = c);
        AddStatRow("Crit Rate", settings.critRateIcon, settings.critRateColor, s => settings.critRateIcon = s, c => settings.critRateColor = c);
        AddStatRow("Crit DMG", settings.critDmgIcon, settings.critDmgColor, s => settings.critDmgIcon = s, c => settings.critDmgColor = c);
        AddStatRow("Speed", settings.speedIcon, settings.speedColor, s => settings.speedIcon = s, c => settings.speedColor = c);
        AddStatRow("Armor", settings.armorIcon, settings.armorColor, s => settings.armorIcon = s, c => settings.armorColor = c);

        // --- CATEGORY BADGES & ICONS ---
        scroll.Add(CreateHeader("Category Badges & Colors"));

        AddStatRow("Survival", settings.survivalIcon, settings.survivalColor, s => settings.survivalIcon = s, c => settings.survivalColor = c);
        AddStatRow("Offense", settings.offenseIcon, settings.offenseColor, s => settings.offenseIcon = s, c => settings.offenseColor = c);
        AddStatRow("Mobility", settings.mobilityIcon, settings.mobilityColor, s => settings.mobilityIcon = s, c => settings.mobilityColor = c);
        AddStatRow("Defense", settings.defenseIcon, settings.defenseColor, s => settings.defenseIcon = s, c => settings.defenseColor = c);
        AddStatRow("Critical", settings.criticalIcon, settings.criticalColor, s => settings.criticalIcon = s, c => settings.criticalColor = c);

        // --- CARD TILE & SOCKET STYLING ---
        scroll.Add(CreateHeader("Card Tile & Socket Styling"));

        var cardBgSpriteField = new ObjectField("Card Background Sprite")
        {
            objectType = typeof(Sprite),
            value = settings.cardBackgroundSprite
        };
        cardBgSpriteField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Card Background Sprite");
            settings.cardBackgroundSprite = evt.newValue as Sprite;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(cardBgSpriteField);

        var cardTileBgColor = new ColorField("Card Tile Background") { value = settings.cardTileBackgroundColor };
        cardTileBgColor.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Card Tile Background");
            settings.cardTileBackgroundColor = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(cardTileBgColor);

        var socketBgSpriteField = new ObjectField("Icon Socket Sprite")
        {
            objectType = typeof(Sprite),
            value = settings.socketBackgroundSprite
        };
        socketBgSpriteField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Socket Background Sprite");
            settings.socketBackgroundSprite = evt.newValue as Sprite;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(socketBgSpriteField);

        var socketBorderColorField = new ColorField("Socket Border Accent") { value = settings.socketBorderColor };
        socketBorderColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Socket Border Accent");
            settings.socketBorderColor = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(socketBorderColorField);

        // --- HUD TRIGGER BUTTONS ---
        scroll.Add(CreateHeader("HUD Trigger Buttons (Top HUD)"));

        var btnSizeSlider = new Slider("Button Size (px)", 40f, 80f) { value = settings.hudButtonSize, showInputField = true };
        btnSizeSlider.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "HUD Button Size");
            settings.hudButtonSize = evt.newValue;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(btnSizeSlider);

        var hudBtnColorField = new ColorField("HUD Button Background Color") { value = settings.hudButtonColor };
        hudBtnColorField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "HUD Button Color");
            settings.hudButtonColor = evt.newValue;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(hudBtnColorField);

        var buffBtnSpriteField = new ObjectField("Buffs Button Icon / Sprite")
        {
            objectType = typeof(Sprite),
            value = settings.buffButtonSprite
        };
        buffBtnSpriteField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Buff Button Sprite");
            settings.buffButtonSprite = evt.newValue as Sprite;
            EditorUtility.SetDirty(settings);
            UpdatePreview();
        });
        scroll.Add(buffBtnSpriteField);

        var pauseBtnSpriteField = new ObjectField("Pause Button Icon / Sprite")
        {
            objectType = typeof(Sprite),
            value = settings.pauseButtonSprite
        };
        pauseBtnSpriteField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(settings, "Pause Button Sprite");
            settings.pauseButtonSprite = evt.newValue as Sprite;
            EditorUtility.SetDirty(settings);
        });
        scroll.Add(pauseBtnSpriteField);

        _inspectorContainer.Add(scroll);
    }

    private static void PlayClipPreview(AudioClip clip)
    {
        if (clip == null) return;
        var method = typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil")?.GetMethod("PlayPreviewClip", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public, null, new System.Type[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
        method?.Invoke(null, new object[] { clip, 0, false });
    }

    private static void StopAllClipsPreview()
    {
        var method = typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil")?.GetMethod("StopAllPreviewClips", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
        method?.Invoke(null, null);
    }

    private void ClearPreview()
    {
        _previewTitle.text = "";
        _previewDesc.text = "";
        _previewValue.text = "";
        _previewIcon.style.backgroundImage = null;
        _previewBackground.style.backgroundImage = null;
        _previewBackground.style.backgroundColor = new StyleColor(Color.clear);
        _quickIcon.style.backgroundImage = null;
        _quickBg.style.backgroundImage = null;
        _quickSel.style.backgroundImage = null;
        
        var previewContainer = rootVisualElement.Q<VisualElement>(className: "preview-container");
        if (previewContainer != null) previewContainer.style.display = DisplayStyle.None;
        if (_spriteAssignmentsSection != null) _spriteAssignmentsSection.style.display = DisplayStyle.None;
    }

    private void UpdatePreview()
    {
        var previewContainer = rootVisualElement.Q<VisualElement>(className: "preview-container");

        if (_currentDataType == DataType.LootDrops)
        {
            if (_selectedLootDrop == null)
            {
                ClearPreview();
                return;
            }

            if (previewContainer != null) previewContainer.style.display = DisplayStyle.Flex;
            if (_spriteAssignmentsSection != null) _spriteAssignmentsSection.style.display = DisplayStyle.None;

            var loot = _selectedLootDrop.GetComponent<LootItem>();
            Transform visual = loot != null && loot.visualModel != null ? loot.visualModel : (_selectedLootDrop.transform.childCount > 0 ? _selectedLootDrop.transform.GetChild(0) : null);
            string scaleStr = visual != null ? $"{visual.localScale.x:0.#}x" : "1x";

            _previewTitle.text = _selectedLootDrop.name.ToUpper();
            _previewDesc.text = loot != null 
                ? $"Type: {loot.type}\nAmount: {loot.amount}\nVisual Scale: {scaleStr}\nSpeed: {loot.worldMoveSpeed} m/s" 
                : "No LootItem component";

            _previewValue.text = loot != null ? (loot.type == LootItem.LootType.Ammo ? $"+{loot.amount} AMMO" : (loot.type == LootItem.LootType.Weapon ? loot.specificWeaponID : $"+{loot.amount}")) : "";

            _previewIcon.style.backgroundImage = null;
            _previewBackground.style.backgroundImage = null;
            _previewBackground.style.backgroundColor = new StyleColor(new Color(0.10f, 0.18f, 0.28f));
            return;
        }
        
        if (_currentDataType == DataType.Audio)
        {
            if (_audioDatabase == null) LoadOrCreateAudioDatabase();
            if (previewContainer != null) previewContainer.style.display = DisplayStyle.Flex;
            if (_spriteAssignmentsSection != null) _spriteAssignmentsSection.style.display = DisplayStyle.None;

            _previewTitle.text = "PERIMETER BREACH";
            _previewDesc.text = $"Adaptive Dual-Layer Audio System\nMaster: {Mathf.RoundToInt(_audioDatabase.masterVolume * 100)}% | Music: {Mathf.RoundToInt(_audioDatabase.musicVolume * 100)}% | SFX: {Mathf.RoundToInt(_audioDatabase.sfxVolume * 100)}%\nLayer 0: Continuous Groove | Layer 1: Combat Intensity";
            _previewValue.text = "DYNAMIC";

            _previewIcon.style.backgroundImage = null;
            _previewBackground.style.backgroundImage = null;
            _previewBackground.style.backgroundColor = new StyleColor(new Color(0.08f, 0.16f, 0.28f));
            return;
        }

        if (_currentDataType == DataType.DamageNumbers)
        {
            if (_damageNumberSettings == null) LoadOrCreateDamageNumberSettings();
            if (previewContainer != null) previewContainer.style.display = DisplayStyle.Flex;
            if (_spriteAssignmentsSection != null) _spriteAssignmentsSection.style.display = DisplayStyle.None;

            _previewTitle.text = "DAMAGE NUMBERS";
            _previewDesc.text = $"3D Worldspace Floating TextMeshPro\nFont Size: {_damageNumberSettings.baseFontSize:F1} | Head Scale: {_damageNumberSettings.bossHeadScale:F2}x | Leg: {_damageNumberSettings.bossLegScale:F2}x\nEnemy Height: +{_damageNumberSettings.enemyHeadHeightOffset:F2}m | Boss Cam Offset: {_damageNumberSettings.bossCameraOffset:F2}m\nDuration: {_damageNumberSettings.duration:F2}s | Float: {_damageNumberSettings.floatUpSpeed:F1}";
            _previewValue.text = "3D TEXT";

            _previewIcon.style.backgroundImage = null;
            _previewBackground.style.backgroundImage = null;
            _previewBackground.style.backgroundColor = new StyleColor(new Color(0.25f, 0.16f, 0.05f));
            return;
        }

        if (_currentDataType == DataType.BuffModal)
        {
            if (_buffModalSettings == null) LoadOrCreateBuffModalSettings();
            if (previewContainer != null) previewContainer.style.display = DisplayStyle.Flex;
            if (_spriteAssignmentsSection != null) _spriteAssignmentsSection.style.display = DisplayStyle.None;

            _previewTitle.text = "ACTIVE BUFFS & STATS";
            _previewDesc.text = $"Holographic Sci-Fi Tablet HUD\nFrame: {_buffModalSettings.dialogWidth:F0}x{_buffModalSettings.dialogHeight:F0} | HUD Button: {_buffModalSettings.hudButtonSize:F0}px\nCore Stats: HP, Damage, Crit Rate, Crit DMG, Speed, Armor\nCategories: Survival, Offense, Mobility, Defense, Critical";
            _previewValue.text = "SCI-FI HUD";

            _previewIcon.style.backgroundImage = _buffModalSettings.buffButtonSprite != null ? new StyleBackground(_buffModalSettings.buffButtonSprite) : null;
            _previewBackground.style.backgroundImage = null;
            _previewBackground.style.backgroundColor = new StyleColor(new Color(0.04f, 0.08f, 0.14f));
            return;
        }

        if (_currentDataType == DataType.Enemy)
        {
            if (_selectedEnemy == null)
            {
                ClearPreview();
                return;
            }

            if (previewContainer != null) previewContainer.style.display = DisplayStyle.Flex;
            if (_spriteAssignmentsSection != null) _spriteAssignmentsSection.style.display = DisplayStyle.None;

            _previewTitle.text = string.IsNullOrEmpty(_selectedEnemy.enemyName) ? "UNNAMED" : _selectedEnemy.enemyName.ToUpper();
            _previewDesc.text = $"HP: {_selectedEnemy.maxHealth} | Speed: {_selectedEnemy.moveSpeed}\nDamage: {_selectedEnemy.damage} | Dmg Reduction: {_selectedEnemy.damageReduction:F0}%\nLevels: {_selectedEnemy.minSpawnLevel} - {_selectedEnemy.maxSpawnLevel}";
            _previewValue.text = _selectedEnemy.category.ToString().ToUpper();

            Texture2D previewTex = null;
            if (_selectedEnemy.prefab != null)
            {
                previewTex = AssetPreview.GetAssetPreview(_selectedEnemy.prefab.gameObject);
                if (previewTex == null)
                {
                    previewTex = AssetPreview.GetMiniThumbnail(_selectedEnemy.prefab.gameObject);
                }
            }

            if (previewTex != null)
            {
                _previewIcon.style.backgroundImage = new StyleBackground(previewTex);
            }
            else
            {
                _previewIcon.style.backgroundImage = null;
            }

            Color bgColor = _selectedEnemy.category switch
            {
                EnemyCategory.Boss => new Color(0.35f, 0.12f, 0.12f),
                EnemyCategory.Elite => new Color(0.25f, 0.12f, 0.35f),
                _ => new Color(0.12f, 0.2f, 0.3f)
            };

            _previewBackground.style.backgroundImage = null;
            _previewBackground.style.backgroundColor = new StyleColor(bgColor);
            return;
        }

        if (_selectedItem == null)
        {
            ClearPreview();
            return;
        }

        if (_spriteAssignmentsSection != null) _spriteAssignmentsSection.style.display = DisplayStyle.Flex;

        if (_currentDataType == DataType.UpgradeCard && _selectedItem is UpgradeCard _selectedCard)
        {
            if (previewContainer != null) previewContainer.style.display = DisplayStyle.Flex;
            
            _previewTitle.text = _selectedCard.cardName;
            
            string descText = "";
            if (!string.IsNullOrEmpty(_selectedCard.category))
            {
                descText += $"<b>[{_selectedCard.category}]</b>\n";
            }
            descText += _selectedCard.description;
            if (!string.IsNullOrEmpty(_selectedCard.flavorText))
            {
                descText += $"\n\n<i>\"{_selectedCard.flavorText}\"</i>";
            }
            _previewDesc.text = descText;
            
            _previewValue.text = "";
            if (_selectedCard.effects != null && _selectedCard.effects.Count > 0)
            {
                var firstFx = _selectedCard.effects[0];
                string suffix = firstFx.upgradeType switch
                {
                    UpgradeType.DamageBoost => "%",
                    UpgradeType.MaxHealth => " HP",
                    UpgradeType.SpeedBoost => " SPD",
                    UpgradeType.CritRate => "% CRIT",
                    UpgradeType.CritDamage => "% CDMG",
                    UpgradeType.ArmorPerKill => " ARM",
                    _ => ""
                };
                _previewValue.text = $"+{firstFx.upgradeValue}{suffix}";
            }

            _previewIcon.style.backgroundImage = _selectedCard.cardIcon != null ? new StyleBackground(_selectedCard.cardIcon) : null;
            
            if (_selectedCard.rarityBackgroundImage != null)
            {
                _previewBackground.style.backgroundImage = new StyleBackground(_selectedCard.rarityBackgroundImage);
                _previewBackground.style.backgroundColor = new StyleColor(Color.clear);
            }
            else
            {
                _previewBackground.style.backgroundImage = null;
                _previewBackground.style.backgroundColor = new StyleColor(_selectedCard.rarityColor);
            }
            
            _quickIcon.style.backgroundImage = _selectedCard.cardIcon != null ? new StyleBackground(_selectedCard.cardIcon) : null;
            _quickBg.style.backgroundImage = _selectedCard.rarityBackgroundImage != null ? new StyleBackground(_selectedCard.rarityBackgroundImage) : null;
            _quickSel.style.backgroundImage = _selectedCard.selectedCardSprite != null ? new StyleBackground(_selectedCard.selectedCardSprite) : null;
        }
        else if (_currentDataType == DataType.Weapon && _selectedItem is WeaponData _selectedWeapon)
        {
            if (previewContainer != null) previewContainer.style.display = DisplayStyle.Flex;
            
            _previewTitle.text = _selectedWeapon.weaponName;
            _previewDesc.text = $"Damage: {_selectedWeapon.baseDamage}\nFire Rate: {_selectedWeapon.fireRate}\nMag: {_selectedWeapon.magSize}";
            _previewValue.text = _selectedWeapon.category.ToString();

            _previewIcon.style.backgroundImage = _selectedWeapon.icon != null ? new StyleBackground(_selectedWeapon.icon) : null;
            _previewBackground.style.backgroundImage = null;
            _previewBackground.style.backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f));
            
            _quickIcon.style.backgroundImage = _selectedWeapon.icon != null ? new StyleBackground(_selectedWeapon.icon) : null;
            _quickBg.style.backgroundImage = null;
            _quickSel.style.backgroundImage = null;
        }
        else
        {
            ClearPreview();
        }
    }

    private void CreateNewItem()
    {
        if (_currentDataType == DataType.DamageNumbers || _currentDataType == DataType.BuffModal || _currentDataType == DataType.LootDrops) return;

        if (_currentDataType == DataType.Enemy)
        {
            LoadOrCreateEnemyDatabase();
            if (_enemyDatabase == null) return;

            string enemyName = string.IsNullOrEmpty(_newItemNameField.value) ? "New Enemy" : _newItemNameField.value;
            EnemyEntry newEnemy = new EnemyEntry();
            newEnemy.enemyName = enemyName;

            Undo.RecordObject(_enemyDatabase, "Create Enemy");
            if (_enemyDatabase.enemyTypes == null) _enemyDatabase.enemyTypes = new List<EnemyEntry>();
            _enemyDatabase.enemyTypes.Add(newEnemy);
            EditorUtility.SetDirty(_enemyDatabase);
            AssetDatabase.SaveAssets();

            RefreshList();

            int index = _filteredEnemies.IndexOf(newEnemy);
            if (index >= 0)
            {
                _itemListView.SetSelection(index);
                _itemListView.ScrollToItem(index);
            }
            return;
        }

        if (_currentDataType == DataType.Audio)
        {
            if (_audioDatabase == null) LoadOrCreateAudioDatabase();
            Undo.RecordObject(_audioDatabase, "Add Weapon Profile");
            string profileName = string.IsNullOrEmpty(_newItemNameField.value) ? "New Weapon Profile" : _newItemNameField.value;
            if (_audioDatabase.weaponProfiles == null) _audioDatabase.weaponProfiles = new List<WeaponAudioProfile>();
            _audioDatabase.weaponProfiles.Add(new WeaponAudioProfile { displayName = profileName, weaponID = profileName.Replace(" ", "_") });
            EditorUtility.SetDirty(_audioDatabase);
            AssetDatabase.SaveAssets();
            BuildAudioInspector(_audioDatabase);
            return;
        }

        ScriptableObject newItem = null;
        string fullPath = "";
        
        if (_currentDataType == DataType.UpgradeCard)
        {
            string path = "Assets/ScriptableObjects/Cards";
            if (!System.IO.Directory.Exists(path)) System.IO.Directory.CreateDirectory(path);

            string assetName = string.IsNullOrEmpty(_newItemNameField.value) ? "New Upgrade Card" : _newItemNameField.value;
            fullPath = AssetDatabase.GenerateUniqueAssetPath($"{path}/{assetName}.asset");

            var newCard = ScriptableObject.CreateInstance<UpgradeCard>();
            newCard.cardName = assetName;
            newItem = newCard;
        }
        else if (_currentDataType == DataType.Weapon)
        {
            string path = "Assets/Resources/Weapons";
            if (!System.IO.Directory.Exists(path)) System.IO.Directory.CreateDirectory(path);

            string assetName = string.IsNullOrEmpty(_newItemNameField.value) ? "New Weapon" : _newItemNameField.value;
            fullPath = AssetDatabase.GenerateUniqueAssetPath($"{path}/{assetName}.asset");

            var newWpn = ScriptableObject.CreateInstance<WeaponData>();
            newWpn.weaponName = assetName;
            newWpn.weaponID = assetName.Replace(" ", "_");
            newItem = newWpn;
        }

        if (newItem != null)
        {
            AssetDatabase.CreateAsset(newItem, fullPath);
            AssetDatabase.SaveAssets();
        }
        
        RefreshList();
        
        int idx = _filteredItems.IndexOf(newItem);
        if (idx >= 0)
        {
            _itemListView.SetSelection(idx);
            _itemListView.ScrollToItem(idx);
        }
    }

    private void DuplicateSelectedItem()
    {
        if (_currentDataType == DataType.Audio || _currentDataType == DataType.DamageNumbers || _currentDataType == DataType.BuffModal) return;

        if (_currentDataType == DataType.Enemy)
        {
            if (_selectedEnemy == null || _enemyDatabase == null) return;

            Undo.RecordObject(_enemyDatabase, "Duplicate Enemy");
            EnemyEntry duplicate = _selectedEnemy.Clone();
            duplicate.enemyName = _selectedEnemy.enemyName + " Copy";
            if (_selectedEnemy.minionTypes != null && _selectedEnemy.minionTypes.Count > 0)
            {
                duplicate.minionTypes = new List<EnemyEntry>();
                foreach (var m in _selectedEnemy.minionTypes)
                {
                    duplicate.minionTypes.Add(m.Clone());
                }
                duplicate.canSpawnMinions = _selectedEnemy.canSpawnMinions;
                duplicate.minionSpawnInterval = _selectedEnemy.minionSpawnInterval;
            }

            _enemyDatabase.enemyTypes.Add(duplicate);
            EditorUtility.SetDirty(_enemyDatabase);
            AssetDatabase.SaveAssets();

            RefreshList();
            int index = _filteredEnemies.IndexOf(duplicate);
            if (index >= 0)
            {
                _itemListView.SetSelection(index);
                _itemListView.ScrollToItem(index);
            }
            return;
        }

        if (_selectedItem == null) return;
        
        string path = AssetDatabase.GetAssetPath(_selectedItem);
        string newPath = AssetDatabase.GenerateUniqueAssetPath(path);
        
        if (AssetDatabase.CopyAsset(path, newPath))
        {
            AssetDatabase.SaveAssets();
            RefreshList();
            
            var newItem = AssetDatabase.LoadAssetAtPath<ScriptableObject>(newPath);
            int index = _filteredItems.IndexOf(newItem);
            if (index >= 0)
            {
                _itemListView.SetSelection(index);
                _itemListView.ScrollToItem(index);
            }
        }
    }

    private void BuildLootDropInspector(GameObject prefab)
    {
        _inspectorContainer.Clear();
        if (prefab == null) return;
        var loot = prefab.GetComponent<LootItem>();
        if (loot == null) return;

        var scroll = new ScrollView { style = { flexGrow = 1 } };
        _inspectorContainer.Add(scroll);

        VisualElement CreateHeader(string title)
        {
            var h = new Label(title);
            h.AddToClassList("section-header");
            return h;
        }

        // --- TITLE ---
        scroll.Add(CreateHeader($"Loot Drop Prefab: {prefab.name}"));

        // --- 3D VISUAL SIZING & OFFSET ---
        scroll.Add(CreateHeader("3D Visual Sizing & Transform"));

        Transform visual = loot.visualModel != null ? loot.visualModel : (prefab.transform.childCount > 0 ? prefab.transform.GetChild(0) : null);

        if (visual != null)
        {
            var scaleField = new Vector3Field("Visual Model Scale") { value = visual.localScale };
            scaleField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(visual, "Change Visual Scale");
                visual.localScale = evt.newValue;
                EditorUtility.SetDirty(visual);
                EditorUtility.SetDirty(prefab);
                PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
                UpdatePreview();
            });
            scroll.Add(scaleField);

            var posField = new Vector3Field("Visual Model Position") { value = visual.localPosition };
            posField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(visual, "Change Visual Position");
                visual.localPosition = evt.newValue;
                EditorUtility.SetDirty(visual);
                EditorUtility.SetDirty(prefab);
                PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
            });
            scroll.Add(posField);
        }
        else
        {
            var warnLabel = new Label("No visual child model found.") { style = { color = new StyleColor(Color.yellow), marginBottom = 5 } };
            scroll.Add(warnLabel);
        }

        // --- VISUAL ANIMATION ---
        scroll.Add(CreateHeader("Visual Animation (Spin & Hover Bobbing)"));

        var rotSpeed = new Slider("Rotate Speed (°/s)", 0f, 180f) { value = loot.rotateSpeed, showInputField = true };
        rotSpeed.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(loot, "Change Rotate Speed");
            loot.rotateSpeed = evt.newValue;
            EditorUtility.SetDirty(loot);
            EditorUtility.SetDirty(prefab);
        });
        scroll.Add(rotSpeed);

        var bobSpeed = new Slider("Bobbing Speed", 0f, 10f) { value = loot.bobbingSpeed, showInputField = true };
        bobSpeed.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(loot, "Change Bobbing Speed");
            loot.bobbingSpeed = evt.newValue;
            EditorUtility.SetDirty(loot);
            EditorUtility.SetDirty(prefab);
        });
        scroll.Add(bobSpeed);

        var bobHeight = new Slider("Bobbing Height", 0f, 0.5f) { value = loot.bobbingHeight, showInputField = true };
        bobHeight.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(loot, "Change Bobbing Height");
            loot.bobbingHeight = evt.newValue;
            EditorUtility.SetDirty(loot);
            EditorUtility.SetDirty(prefab);
        });
        scroll.Add(bobHeight);

        // --- PICKUP TRIGGER COLLIDER ---
        scroll.Add(CreateHeader("Collection Trigger Collider (Pickup Zone)"));

        var boxCol = prefab.GetComponent<BoxCollider>();
        if (boxCol != null)
        {
            var colSize = new Vector3Field("Trigger Box Size") { value = boxCol.size };
            colSize.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(boxCol, "Change BoxCollider Size");
                boxCol.size = evt.newValue;
                EditorUtility.SetDirty(boxCol);
                EditorUtility.SetDirty(prefab);
            });
            scroll.Add(colSize);

            var colCenter = new Vector3Field("Trigger Box Center") { value = boxCol.center };
            colCenter.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(boxCol, "Change BoxCollider Center");
                boxCol.center = evt.newValue;
                EditorUtility.SetDirty(boxCol);
                EditorUtility.SetDirty(prefab);
            });
            scroll.Add(colCenter);
        }

        // --- GAMEPLAY & DROP SETTINGS ---
        scroll.Add(CreateHeader("Gameplay & Drop Settings"));

        var typeField = new EnumField("Loot Type", loot.type);
        typeField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(loot, "Change Loot Type");
            loot.type = (LootItem.LootType)evt.newValue;
            EditorUtility.SetDirty(loot);
            EditorUtility.SetDirty(prefab);
            _itemListView.RefreshItems();
            UpdatePreview();
        });
        scroll.Add(typeField);

        var amountField = new FloatField(loot.type == LootItem.LootType.Ammo ? "Ammo Count" : "Restoration Amount") { value = loot.amount };
        amountField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(loot, "Change Amount");
            loot.amount = evt.newValue;
            EditorUtility.SetDirty(loot);
            EditorUtility.SetDirty(prefab);
            UpdatePreview();
        });
        scroll.Add(amountField);

        if (loot.type == LootItem.LootType.Ammo)
        {
            var catField = new EnumField("Ammo Category", loot.ammoCategory);
            catField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(loot, "Change Ammo Category");
                loot.ammoCategory = (WeaponCategory)evt.newValue;
                EditorUtility.SetDirty(loot);
                EditorUtility.SetDirty(prefab);
            });
            scroll.Add(catField);
        }
        else if (loot.type == LootItem.LootType.Weapon)
        {
            var wpnIdField = new TextField("Specific Weapon ID") { value = loot.specificWeaponID ?? "" };
            wpnIdField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(loot, "Change Weapon ID");
                loot.specificWeaponID = evt.newValue;
                EditorUtility.SetDirty(loot);
                EditorUtility.SetDirty(prefab);
            });
            scroll.Add(wpnIdField);
        }

        var speedField = new FloatField("Highway Move Speed (m/s)") { value = loot.worldMoveSpeed };
        speedField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(loot, "Change World Move Speed");
            loot.worldMoveSpeed = evt.newValue;
            EditorUtility.SetDirty(loot);
            EditorUtility.SetDirty(prefab);
        });
        scroll.Add(speedField);

        // --- AUDIO SFX ---
        scroll.Add(CreateHeader("Audio SFX"));
        var audioRow = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginBottom = 4 } };
        var sfxField = new ObjectField("Custom Pickup Sound")
        {
            objectType = typeof(AudioClip),
            value = loot.customPickupSound
        };
        sfxField.style.flexGrow = 1;
        sfxField.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(loot, "Change Custom Pickup Sound");
            loot.customPickupSound = evt.newValue as AudioClip;
            EditorUtility.SetDirty(loot);
            EditorUtility.SetDirty(prefab);
        });
        audioRow.Add(sfxField);

        var playSfxBtn = new Button { text = "▶ Test SFX", style = { width = 75, height = 22, marginLeft = 4, backgroundColor = new StyleColor(new Color(0.18f, 0.45f, 0.25f)) } };
        playSfxBtn.clicked += () =>
        {
            AudioClip clip = sfxField.value as AudioClip;
            if (clip == null && _audioDatabase != null)
            {
                EndlessRunner.Audio.LootSoundType st = loot.type switch
                {
                    LootItem.LootType.Health => EndlessRunner.Audio.LootSoundType.HealthPickup,
                    LootItem.LootType.Armor => EndlessRunner.Audio.LootSoundType.ArmorPickup,
                    LootItem.LootType.Ammo => EndlessRunner.Audio.LootSoundType.AmmoPickup,
                    LootItem.LootType.Weapon => EndlessRunner.Audio.LootSoundType.WeaponPickup,
                    _ => EndlessRunner.Audio.LootSoundType.AmmoPickup
                };
                clip = _audioDatabase.GetLootSound(st);
            }
            if (clip != null) PlayClipPreview(clip);
        };
        audioRow.Add(playSfxBtn);
        scroll.Add(audioRow);

        // --- QUICK ACTION ---
        var pingBtn = new Button(() => EditorGUIUtility.PingObject(prefab)) 
        { 
            text = "Select & Highlight Prefab in Project", 
            style = { marginTop = 20, height = 30, unityFontStyleAndWeight = FontStyle.Bold } 
        };
        scroll.Add(pingBtn);
    }

}
