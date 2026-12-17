using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AccusationWindowController : MonoBehaviour
{
    [Serializable]
    public class SuspectSlot
    {
        public Button button;
        public TMP_Text label;
    }

    [SerializeField] PlayerInputReader input;
    [SerializeField] PlayerModeController mode;
    [SerializeField] DoorInteractable door;
    [SerializeField] GameObject root;
    [SerializeField] GameObject choicePanel;
    [SerializeField] GameObject confirmPanel;
    [SerializeField] TMP_Text confirmText;
    [SerializeField] TMP_Text thoughtText;       // новое: мысль героя, внутри Choice
    [SerializeField] Button confirmButton;
    [SerializeField] Button backButton;
    [SerializeField] Button cancelButton;
    [SerializeField] SuspectSlot[] slots;

    MainUIPresenter _presenter;
    int _pendingId = -1;

    public void Init(MainUIPresenter presenter)
    {
        _presenter = presenter;
        door.Used += Open;
        confirmButton.onClick.AddListener(OnConfirm);
        backButton.onClick.AddListener(ShowChoice);
        cancelButton.onClick.AddListener(Close);
        presenter.SessionFinished += OnFinished;
        presenter.SessionStarted += OnStarted;
        presenter.ProgressChanged += RefreshDoor;
        root.SetActive(false);
        RefreshDoor();
    }

    void Update()
    {
        if (root.activeSelf && mode.Mode == PlayerMode.Menu && input.CancelPressed)
            Close();
    }

    // Пересчёт делаем только при смене состояния: PlayerInteractor читает Prompt каждый кадр,
    // и ходить в БД на каждом кадре не нужно.
    void RefreshDoor() =>
        door.HasGrounds = _presenter.GetSuspects().Any(s => s.HasGrounds);

    void Open()
    {
        var all = _presenter.GetSuspects();
        var ready = all.Where(s => s.HasGrounds).ToList();

        for (int i = 0; i < slots.Length; i++)
        {
            bool has = i < ready.Count;
            slots[i].button.gameObject.SetActive(has);
            slots[i].button.onClick.RemoveAllListeners();
            if (!has) continue;
            var s = ready[i];                       // копия для замыкания
            slots[i].label.text = s.Name;
            slots[i].button.onClick.AddListener(() => ShowConfirm(s.Id, s.Name));
        }

        if (ready.Count == 0)
            thoughtText.text = "Я пока не могу никого обвинить. Нужно допросить людей и найти улики.";
        else if (ready.Count < all.Count)
            thoughtText.text = "Насчёт остальных я не уверен. Их нужно ещё допросить.";
        else
            thoughtText.text = "";

        root.SetActive(true);
        ShowChoice();
        mode.Set(PlayerMode.Menu);
    }

    void ShowChoice()
    {
        _pendingId = -1;
        choicePanel.SetActive(true);
        confirmPanel.SetActive(false);
    }

    void ShowConfirm(int id, string npcName)
    {
        _pendingId = id;
        confirmText.text = $"Вы обвиняете: {npcName}.\nРешение необратимо.";
        choicePanel.SetActive(false);
        confirmPanel.SetActive(true);
    }

    void OnConfirm()
    {
        if (_pendingId < 0) return;
        int id = _pendingId;
        root.SetActive(false);
        _presenter.Accuse(id);                      // дальше сработает SessionFinished
    }

    void Close()
    {
        root.SetActive(false);
        mode.Set(PlayerMode.Exploring);
    }

    void OnFinished() { root.SetActive(false); mode.Set(PlayerMode.Menu); }

    void OnStarted()
    {
        root.SetActive(false);
        mode.Set(PlayerMode.Exploring);
        RefreshDoor();                              // новая сессия: основания обнуляются
    }

    void OnDestroy()
    {
        if (door != null) door.Used -= Open;
        if (_presenter == null) return;
        _presenter.SessionFinished -= OnFinished;
        _presenter.SessionStarted -= OnStarted;
        _presenter.ProgressChanged -= RefreshDoor;
    }
}