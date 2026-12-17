using UnityEngine;

public class DialogueWindowController : MonoBehaviour
{
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private PlayerModeController mode;
    [SerializeField] private GameObject windowRoot;

    private MainUIPresenter _presenter;
    private NpcActor[] _npcs;

    public void Init(MainUIPresenter presenter)
    {
        _presenter = presenter;
        windowRoot.SetActive(false);

        _npcs = FindObjectsByType<NpcActor>(FindObjectsSortMode.None);
        foreach (var npc in _npcs) npc.DialogueRequested += Open;

        presenter.SessionStarted += Close;      // новая игра: закрыть и вернуть управление
        presenter.SessionFinished += OnFinished;
    }

    public void Open(int npcId)
    {
        windowRoot.SetActive(true);
        mode.Set(PlayerMode.Dialogue);
        _presenter.OpenDialogue(npcId);
    }

    public void Close()
    {
        windowRoot.SetActive(false);
        mode.Set(PlayerMode.Exploring);
    }

    // После вердикта режим Menu выставляет AccusationWindowController, здесь только прячем окно
    void OnFinished() => windowRoot.SetActive(false);

    void Update()
    {
        if (mode.Mode == PlayerMode.Dialogue && input.CancelPressed) Close();
    }

    void OnDestroy()
    {
        if (_npcs != null)
            foreach (var npc in _npcs) if (npc != null) npc.DialogueRequested -= Open;
        if (_presenter == null) return;
        _presenter.SessionStarted -= Close;
        _presenter.SessionFinished -= OnFinished;
    }
}