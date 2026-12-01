using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TankCreator : MonoBehaviour
{
    [Tooltip("1-Hull, 2-Turret, 3-Gun")]
    [SerializeField] private List<Button> SectionButtons;

    #region Part Prefabs

    private List<PartSave> _allParts = new();
    #endregion

    [SerializeField] private PartStatsWindow _partStatsWindow;
    [SerializeField] private TankBehaviour _firstTank;
    [SerializeField] private PartButton _partButtonPrefab;
    [SerializeField] private RectTransform _partButtonParent;

    [SerializeField] private PartSlot _partSlotPrefab;
    [SerializeField] private List<PartSlot> _partSlotsList;

    private Dictionary<ITankPart, PartSave> _createdParts = new();
    private List<PartButton> _createdButtons = new();

    private ITankPart _currentPart;
    protected ITankPart currentPart
    {
        get => _currentPart;
        set
        {
            _currentPart = value;
            OnChangingPart?.Invoke(_currentPart);
        }
    }

    private PartSave _currentPartSave;

    private ITankPart _currentHull;

    private int _currentSort = -1;

    public System.Action<ITankPart> OnChangingPart;

    private void Start()
    {
        PlayerInstance.Instance.OnDataLoaded += Initialize;

        SectionButtons[0].onClick.AddListener(() =>
        {
            ClearButtons();
            CreatePartButtons(_allParts);
            _currentSort = -1;
        });
        SectionButtons[1].onClick.AddListener(() =>
        {
            ClearButtons();
            CreatePartButtons(GetSortedParts(PartType.Hull));

        });
        SectionButtons[2].onClick.AddListener(() =>
        {
            ClearButtons();
            CreatePartButtons(GetSortedParts(PartType.Turret));

        });
        SectionButtons[3].onClick.AddListener(() =>
        {
            ClearButtons();
            CreatePartButtons(GetSortedParts(PartType.Gun));

        });

        _partStatsWindow.OnButtoPressed += SellOrDisconect;
        _partStatsWindow.ClearAll();

        _partStatsWindow.ActivateButton(false);

        OnChangingPart += ChangePartStatsButtonName;
        OnChangingPart += CheckCurrentPartNull;
    }

    [ContextMenu("Initialize")]
    private void Initialize()
    {
        PlayerInstance.Instance.OnDataPartsUpdated += UpdateData;

        if (PlayerInstance.Instance.PlayerData.CurrentTank == null)
        {
            GetFirstTank();
            PlayerInstance.Instance.Save();
        }

        ClearHull();
        _currentHull = PartSaveToTankParts(PlayerInstance.Instance.PlayerData.CurrentTank, out var createdParts);

        foreach (var item in createdParts)
            _createdParts.Add(item.Value, item.Key);

        _allParts = PlayerInstance.Instance.PlayerData.InventoryParts;

        UpdateData();

        if (_currentHull != null)
            _currentHull.GameObject.transform.position = Vector3.zero;

    }

    private void UpdateData()
    {
        ClearButtons();

        if (_currentSort == -1)
            CreatePartButtons(_allParts);
        else
            CreatePartButtons(GetSortedParts((PartType)_currentSort));

    }

    private void GetFirstTank()
    {
        _firstTank.HullArmor.PartContainer.FindMyParts();
        _firstTank.HullArmor.PartContainer.TurretPlace[0].Part.PartContainer.FindMyParts();
        PlayerInstance.Instance.PlayerData.CurrentTank = TankPartsToPartSave(_firstTank.HullArmor);
    }

    private void SellOrDisconect()
    {
        if (currentPart == null)
            return;

        if (currentPart.IsBuiltIn)
            return;

        if (GetPartsList(_currentHull).Contains(currentPart))
        {
            //Disconnect\\

            if (_createdParts[currentPart].PartSlotsTurret.Count > 0 &&
            _createdParts[currentPart].PartSlotsGuns.Count > 0)
            {
                Debug.Log("Can t remove while attached parts");
                return;
            }

            var disconnectedParts = GetPartsList(_currentPart);

            //Find and remove part on which placed currentPart from PartSave
            foreach (var item in _createdParts.Values)
            {
                item.RemovePartFromTurrets(_createdParts[currentPart]);
                item.RemovePartFromGuns(_createdParts[currentPart]);
            }

            //Find and remove part on which placed currentPart from ITankPart
            foreach (var part in _createdParts.Keys)
            {
                if (part.PartContainer == null)
                    continue;

                foreach (var slot in part.PartContainer.TurretPlace)
                {
                    if (slot.Part == currentPart)
                        slot.Part = null;
                }

                foreach (var slot in part.PartContainer.GunPlace)
                {
                    if (slot.Part == currentPart)
                        slot.Part = null;
                }
            }

            foreach (var part in disconnectedParts)
            {
                _allParts.Add(_createdParts[part]);
                _createdParts.Remove(part);
            }

            Destroy(currentPart.GameObject);

            if (currentPart is HullArmor && currentPart == _currentHull)
                _currentHull = null;

            currentPart = null;
            _currentPartSave = null;

            _partStatsWindow.ClearAll();
            ChangePartStatsButtonName(currentPart);
            UpdateData();

            SaveParts();

            if (_currentHull == null)
                return;

            ClearSlots();
            //ShowSlots(true);
        }
        else
        {
            if (currentPart == null)
                return;

            //Sell\\
            PlayerInstance.Instance.ChangeMoney(10);

            _allParts.Remove(_currentPartSave);

            Destroy(currentPart.GameObject);


            currentPart = null;
            _currentPartSave = null;

            UpdateData();
        }
    }

    private void LateUpdate()
    {
        bool isPressed = false;
        Vector2 pointPosition = Vector2.one;

        if (Touchscreen.current != null && SwipeCameraController.GetActiveTouches() == 1)
        {
            isPressed = true;
            var touch = Touchscreen.current.primaryTouch;
            pointPosition = touch.position.ReadValue();

        }
        else if (Mouse.current != null)
        {
            isPressed = Mouse.current.leftButton.wasPressedThisFrame;
            pointPosition = Mouse.current.position.ReadValue();
        }

        if (isPressed)
        {
            var ray = Camera.main.ScreenPointToRay(pointPosition);

            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                var part = hit.collider.GetComponentInParent<ITankPart>();

                if (part != null)
                {
                    if (currentPart != null && !GetPartsList(_currentHull).Contains(currentPart))
                        Destroy(currentPart.GameObject);

                    currentPart = part;
                    _currentPartSave = _createdParts[currentPart];

                    SetStats(currentPart);
                    return;
                }

                if (currentPart is HullArmor)
                {
                    TryPlaceHullArmor();
                    return;
                }


                PlacePart(hit.collider.GetComponent<PartSlot>());
            }
        }
    }

    private List<PartSave> GetSortedParts(PartType partType)
    {
        _currentSort = (int)partType;

        List<PartSave> parts = new();

        foreach (var item in _allParts)
        {
            if (item.PartType == partType)
                parts.Add(item);
        }

        return parts;
    }

    private void CreatePartButtons(List<PartSave> parts)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            int index = i;
            var partSave = parts[index];

            var pB = Instantiate(_partButtonPrefab);
            pB.transform.SetParent(_partButtonParent);
            _createdButtons.Add(pB);
            pB.PartNameText.text = Shop.AddSpacesToString(parts[index].PartName);
            pB.Button.onClick.AddListener(() => SetCurrentPart(
                partSave,
                CreatePart(PartsLoader.LoadPart(parts[index].PartName, parts[index].PartType).GetComponent<ITankPart>()))
                );
        }
    }

    private void SetCurrentPart(PartSave partSave, ITankPart tankPart)
    {
        if (currentPart != null && !GetPartsList(_currentHull).Contains(currentPart))
        {
            _createdParts.Remove(currentPart);
            Destroy(currentPart.GameObject);
        }

        currentPart = tankPart;
        _currentPartSave = partSave;
        SetStats(currentPart);

        _createdParts.Add(currentPart, _currentPartSave);

        if (tankPart.PartContainer != null)
        {
            foreach (var slot in tankPart.PartContainer.TurretPlace)
                if (slot.Part != null)
                    _createdParts.Add(slot.Part, ConversionFromPart(slot.Part));

            foreach (var slot in tankPart.PartContainer.GunPlace)
                if (slot.Part != null)
                    _createdParts.Add(slot.Part, ConversionFromPart(slot.Part));
        }

        SaveParts();
        ShowSlots(currentPart);
    }

    private static ITankPart CreatePart(ITankPart tankPartPrefab)
    {
        var part = Instantiate(tankPartPrefab.GameObject, Vector3.one * 999, Quaternion.identity).GetComponent<ITankPart>();
        part.GameObject.name = tankPartPrefab.GameObject.name;

        if (part.PartContainer != null)
        {
            foreach (var slot in part.PartContainer.TurretPlace)
            {
                if (slot.Parent.childCount <= 0)
                    continue;

                var child = slot.Parent.GetChild(0);

                if (child != null)
                    slot.Part = child.gameObject.GetComponent<ITankPart>();
            }

            foreach (var slot in part.PartContainer.GunPlace)
            {
                if (slot.Parent.childCount <= 0)
                    continue;

                var child = slot.Parent.GetChild(0);

                if (child != null)
                    slot.Part = child.gameObject.GetComponent<ITankPart>();
            }
        }
        return part;
    }

    private void ClearButtons()
    {
        foreach (var item in _createdButtons)
            Destroy(item.gameObject);

        _createdButtons.Clear();
    }

    private void TryPlaceHullArmor()
    {
        if (_currentHull != null)
            return;

        _currentHull = currentPart;
        _allParts.Remove(_currentPartSave);
        _currentPartSave = null;
        currentPart = null;

        _currentHull.GameObject.transform.position = Vector3.zero;

        SaveParts();
        ClearSlots();
        UpdateData();
    }

    private void PlacePart(PartSlot partSlot)
    {
        if (partSlot == null)
            return;

        partSlot.Slot.Part = currentPart;
        currentPart.GameObject.transform.SetParent(partSlot.Slot.Parent);
        currentPart.GameObject.transform.localPosition = Vector3.zero;

        _allParts.Remove(_currentPartSave);
        currentPart = null;
        _currentPartSave = null;

        SaveParts();
        ClearSlots();
        UpdateData();
    }

    private void SaveParts()
    {
        PlayerInstance.Instance.PlayerData.CurrentTank = TankPartsToPartSave(_currentHull);
        PlayerInstance.Instance.Save();
    }

    private void ShowSlots(ITankPart part)
    {
        ClearSlots();

        if (_currentHull == null)
            return;

        Queue<ITankPart> partQueue = new();

        partQueue.Enqueue(_currentHull);

        ITankPart currentQueuePart;

        while (partQueue.Count != 0)
        {
            currentQueuePart = partQueue.Dequeue();

            if (currentQueuePart.PartContainer == null)
                continue;



            var containerSlots = currentQueuePart.PartContainer.TurretPlace;
            for (int i = 0; i < containerSlots.Count; i++)
            {
                if (containerSlots[i].Part != null)
                    partQueue.Enqueue(containerSlots[i].Part);
                else if (part is TurretMovement)
                    CreateSlotForPart(containerSlots[i], containerSlots[i].Parent, i);
            }


            containerSlots = currentQueuePart.PartContainer.GunPlace;
            for (int i = 0; i < containerSlots.Count; i++)
            {
                if (containerSlots[i].Part != null)
                    partQueue.Enqueue(containerSlots[i].Part);
                else if (part is Gun)
                    CreateSlotForPart(containerSlots[i], containerSlots[i].Parent, i);
            }

        }
    }

    public static List<ITankPart> GetPartsList(ITankPart FirstPart)
    {
        List<ITankPart> allParts = new();

        Queue<ITankPart> partQueue = new();
        if (FirstPart == null)
            return allParts;


        partQueue.Enqueue(FirstPart);
        allParts.Add(FirstPart);

        ITankPart currentQueuePart;

        while (partQueue.Count != 0)
        {
            currentQueuePart = partQueue.Dequeue();

            if (currentQueuePart == null || currentQueuePart.PartContainer == null)
                continue;

            GetPartsFromList(currentQueuePart.PartContainer.TurretPlace);
            GetPartsFromList(currentQueuePart.PartContainer.GunPlace);
        }

        return allParts;

        void GetPartsFromList(List<PartContainerSlot> partContainerSlots)
        {
            for (int i = 0; i < partContainerSlots.Count; i++)
            {
                if (partContainerSlots[i].Part != null)
                {
                    partQueue.Enqueue(partContainerSlots[i].Part);
                    allParts.Add(partContainerSlots[i].Part);
                }
            }
        }
    }

    public static List<PartSave> GetPartSaveLit(PartSave partSave)
    {
        List<PartSave> allParts = new();

        Queue<PartSave> partQueue = new();
        if (partSave == null)
            return allParts;

        partQueue.Enqueue(partSave);
        allParts.Add(partSave);

        PartSave currentQueuePart;

        while (partQueue.Count != 0)
        {
            currentQueuePart = partQueue.Dequeue();

            if (currentQueuePart == null)
                continue;

            GetPartsFromList(currentQueuePart.PartSlotsTurret);
            GetPartsFromList(currentQueuePart.PartSlotsGuns);
        }

        return allParts;

        void GetPartsFromList(List<PartSaveSlotInfo> partContainerSlots)
        {
            foreach (var item in partContainerSlots)
            {
                partQueue.Enqueue(item.partSave);
                allParts.Add(item.partSave);
            }
        }
    }

    private void CreateSlotForPart(PartContainerSlot container, Transform parent, int index)
    {
        var slot = Instantiate(_partSlotPrefab);
        slot.Slot = container;
        slot.transform.position = parent.position;
        slot.Index = index;

        _partSlotsList.Add(slot);
    }

    private void SetStats(ITankPart tankPart)
    {
        _partStatsWindow.ClearAll();

        _partStatsWindow.SetPartName(Shop.AddSpacesToString(tankPart.GameObject.name));
        _partStatsWindow.AddDescription(tankPart.GetDescriptions().ToArray());
    }

    private void ChangePartStatsButtonName(ITankPart part)
    {
        if (part == null)
        {
            _partStatsWindow.SetButtonText("");
            _partStatsWindow.ActivateButton(false);

            return;
        }

        _partStatsWindow.ActivateButton(true);

        if (GetPartsList(_currentHull).Contains(part))
        {
            _partStatsWindow.SetButtonText("Disconnect");
        }
        else
        {
            _partStatsWindow.SetButtonText("Sell");
        }

    }

    private void CheckCurrentPartNull(ITankPart part)
    {
        if (part == null)
            _partStatsWindow.ClearAll();
    }

    private void ClearSlots()
    {
        foreach (var item in _partSlotsList)
        {
            Destroy(item.gameObject);
        }

        _partSlotsList.Clear();
    }

    private void ClearHull()
    {
        foreach (var item in GetPartsList(_currentHull))
        {

            _allParts.Add(_createdParts[item]);
            _createdParts[item].RemoveAll();
            _createdParts.Remove(item);
            Destroy(item.GameObject);
        }

    }

    #region Save and Load

    public static PartSave TankPartsToPartSave(ITankPart hullTankPart)
    {
        if (hullTankPart == null)
            return null;

        Dictionary<ITankPart, PartSave> partsToSave = new();
        Queue<ITankPart> partQueue = new();

        partQueue.Enqueue(hullTankPart);
        ITankPart currentQueuePart;
        PartSave currentPartSave;

        partsToSave.Add(hullTankPart, ConversionFromPart(hullTankPart));

        while (partQueue.Count != 0)
        {
            currentQueuePart = partQueue.Dequeue();
            currentPartSave = partsToSave[currentQueuePart];

            if (currentQueuePart.PartContainer == null)
                continue;

            var containerSlots = currentQueuePart.PartContainer.TurretPlace;
            for (int i = 0; i < containerSlots.Count; i++)
            {
                if (containerSlots[i].Part != null)
                {
                    partQueue.Enqueue(containerSlots[i].Part);

                    var newPart = ConversionFromPart(containerSlots[i].Part);
                    partsToSave.Add(containerSlots[i].Part, newPart);
                    currentPartSave.AddToList(currentPartSave.PartSlotsTurret, i, newPart);
                }
            }

            containerSlots = currentQueuePart.PartContainer.GunPlace;
            for (int i = 0; i < containerSlots.Count; i++)
            {
                if (containerSlots[i].Part != null)
                {
                    partQueue.Enqueue(containerSlots[i].Part);

                    var newPart = ConversionFromPart(containerSlots[i].Part);
                    partsToSave.Add(containerSlots[i].Part, newPart);
                    currentPartSave.AddToList(currentPartSave.PartSlotsGuns, i, newPart);

                }
            }
        }

        return partsToSave[hullTankPart];
    }

    public static ITankPart PartSaveToTankParts(PartSave loadingPart)
    {

        ITankPart firstPart;

        Dictionary<PartSave, ITankPart> convertedParts = new();
        Queue<PartSave> partQueue = new();

        firstPart = CreatePart(PartsLoader.LoadPart(loadingPart.PartName, loadingPart.PartType).GetComponent<HullArmor>());

        convertedParts.Add(loadingPart, firstPart);

        partQueue.Enqueue(loadingPart);
        ITankPart currentQueuePart;
        PartSave currentPartSave;

        while (partQueue.Count != 0)
        {
            currentPartSave = partQueue.Dequeue();
            currentQueuePart = convertedParts[currentPartSave];

            if (currentQueuePart.PartContainer == null)
                continue;

            AddParts(currentPartSave.PartSlotsTurret, currentQueuePart.PartContainer.TurretPlace);
            AddParts(currentPartSave.PartSlotsGuns, currentQueuePart.PartContainer.GunPlace);

        }

        return firstPart;

        void AddParts(List<PartSaveSlotInfo> partSlots, List<PartContainerSlot> currentPartSlots)
        {
            foreach (var item in partSlots)
            {
                partQueue.Enqueue(item.partSave);
                ITankPart tankPart = null;

                if (currentPartSlots[item.partIndex].Parent.childCount == 0)
                {
                    tankPart = CreatePart(PartsLoader.LoadPart(item.partSave.PartName, item.partSave.PartType).GetComponent<ITankPart>());
                }
                else
                {
                    tankPart = currentPartSlots[item.partIndex].Parent.GetChild(0).GetComponent<ITankPart>();
                }



                currentPartSlots[item.partIndex].Part = tankPart;
                tankPart.GameObject.transform.SetParent(currentPartSlots[item.partIndex].Parent);
                tankPart.GameObject.transform.localPosition = Vector3.zero;

                convertedParts.Add(item.partSave, tankPart);
            }
        }
    }

    public static ITankPart PartSaveToTankParts(PartSave loadingPart, out Dictionary<PartSave, ITankPart> createdParts)
    {
        ITankPart firstPart;

        Dictionary<PartSave, ITankPart> convertedParts = new();
        Queue<PartSave> partQueue = new();

        if (loadingPart.PartName == null || loadingPart.PartName.Length < 1)
        {
            createdParts = new();
            return null;
        }

        firstPart = CreatePart(PartsLoader.LoadPart(loadingPart.PartName, loadingPart.PartType).GetComponent<HullArmor>());

        convertedParts.Add(loadingPart, firstPart);

        partQueue.Enqueue(loadingPart);
        ITankPart currentQueuePart;
        PartSave currentPartSave;

        while (partQueue.Count != 0)
        {
            currentPartSave = partQueue.Dequeue();
            currentQueuePart = convertedParts[currentPartSave];

            if (currentQueuePart.PartContainer == null)
                continue;

            var containerSlots = currentPartSave.PartSlotsTurret;

            foreach (var item in containerSlots)
            {
                partQueue.Enqueue(item.partSave);
                var tankPart = CreatePart(PartsLoader.LoadPart(item.partSave.PartName, item.partSave.PartType).GetComponent<ITankPart>());

                currentQueuePart.PartContainer.TurretPlace[item.partIndex].Part = tankPart;
                tankPart.GameObject.transform.SetParent(currentQueuePart.PartContainer.TurretPlace[item.partIndex].Parent);
                tankPart.GameObject.transform.localPosition = Vector3.zero;

                convertedParts.Add(item.partSave, tankPart);
            }

            containerSlots = currentPartSave.PartSlotsGuns;

            foreach (var item in containerSlots)
            {
                partQueue.Enqueue(item.partSave);
                var tankPart = CreatePart(PartsLoader.LoadPart(item.partSave.PartName, item.partSave.PartType).GetComponent<ITankPart>());

                currentQueuePart.PartContainer.GunPlace[item.partIndex].Part = tankPart;
                tankPart.GameObject.transform.SetParent(currentQueuePart.PartContainer.GunPlace[item.partIndex].Parent);
                tankPart.GameObject.transform.localPosition = Vector3.zero;

                convertedParts.Add(item.partSave, tankPart);
            }
        }

        createdParts = convertedParts;

        return firstPart;
    }

    #endregion

    public static PartSave ConversionFromPart(ITankPart part)
    {
        if (part == null)
            return null;

        PartSave partSave = new();

        partSave.PartType = PartTypeSwitcher.GetEnumByType(part.GetType());
        partSave.PartName = part.GameObject.name;

        return partSave;
    }
}
