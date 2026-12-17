using UnityEngine;

public class EvidenceSceneController : MonoBehaviour
{
    MainUIPresenter _presenter;
    EvidencePickup[] _pickups;

    public void Init(MainUIPresenter presenter)
    {
        _presenter = presenter;
        // Include: выключенные (уже найденные) предметы тоже нужны, чтобы вернуть их при новой игре
        _pickups = FindObjectsByType<EvidencePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var p in _pickups) p.Collected += OnCollected;
        _presenter.SessionStarted += Sync;
        Sync();
    }

    void OnCollected(EvidencePickup p, PlayerInteractor who)
    {
        bool isNew = _presenter.CollectEvidence(p.ItemKey, out string itemName);
        p.gameObject.SetActive(false);
        if (isNew) who.ShowMessage($"Найдено: {itemName}");
    }

    void Sync()
    {
        var found = _presenter.GetFoundKeys();
        foreach (var p in _pickups)
            p.gameObject.SetActive(!found.Contains(p.ItemKey));
    }

    void OnDestroy()
    {
        if (_presenter != null) _presenter.SessionStarted -= Sync;
        if (_pickups == null) return;
        foreach (var p in _pickups) if (p != null) p.Collected -= OnCollected;
    }
}