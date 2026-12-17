using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "Detective/Sprite Registry")]
public class SpriteRegistry : ScriptableObject
{
    [System.Serializable] public struct Entry { public string Key; public Sprite Sprite; }
    [SerializeField] private Entry[] _entries;
    private Dictionary<string, Sprite> _map;

    public Sprite Get(string key)
    {
        _map ??= _entries.ToDictionary(e => e.Key, e => e.Sprite);
        return key != null && _map.TryGetValue(key, out var s) ? s : null;
    }
}