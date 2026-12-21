/// <summary>Where saves are kept: PlayerPrefs in the game, a dictionary in tests. Get returns null for
/// a missing key.</summary>
public interface IKeyValueStore
{
    string Get(string key);
    void Set(string key, string value);
    void Flush();
}
