namespace CreepyUtil.Archipelago.WorldFactory;

public partial class MethodFactoryContext<T>(WorldFactory worldFactory, string randomRef, string methodName)
    : MethodFactoryType<T>(methodName) where T : MethodFactoryType<T>
{
    public WorldFactory WorldFactory = worldFactory;
    public RandomContext Random = new(randomRef);
}

public class RandomContext(string randomRef)
{
    /// <summary>
    /// "Generate n random bytes."
    /// </summary>
    public string RandBytes(string n) => $"{randomRef}.randbytes({n})";

    /// <summary>
    /// "Choose a random item from range(stop) or range(start, stop[, step]).<br/><br/>
    /// Roughly equivalent to `choice(range(start, stop, step))` but <br/>
    /// supports arbitrarily large ranges and is optimized for common cases."
    /// </summary>
    public string RandRange(string start, string stop = "None", string step = "1")
        => $"{randomRef}.randrange({start}, {stop}, {step})";

    /// <summary>
    /// "Return random integer in range [a, b], including both end points."
    /// </summary>
    public string RandInt(string a, string b)
        => $"{randomRef}.randint({a}, {b})";

    /// <inheritdoc cref="Choice(string)"/>
    public string Choice(string[] list, bool stringify = true)
        => Choice(ConvertStringArrayToString(list, stringify));

    /// <summary>
    /// "Choose a random element from a non-empty sequence."
    /// </summary>
    public string Choice(string list) => $"{randomRef}.choice({list})";

    /// <summary>
    /// "Shuffle list x in place, and return None."
    /// </summary>
    public string Shuffle(string list) => $"{randomRef}.shuffle({list})";

    /// <inheritdoc cref="Sample(string, string, string)"/>
    public string Sample(string[] list, string k, string counts = "None", bool stringify = true)
        => Sample(ConvertStringArrayToString(list, stringify), k, counts);

    /// <summary>
    /// "Chooses k unique random elements from a population sequence. <br/><br/>
    /// Repeated elements can be specified one at a time or with the optional counts parameter"
    /// </summary>
    public string Sample(string list, string k, string counts = "None")
        => $"{randomRef}.sample({list}, k={k}, counts={counts})";

    /// <inheritdoc cref="Choices(string,string,string,string)"/>
    public string Choices(string[] list, string weights = "None", string cumulativeWeights = "None", string k = "1",
        bool stringify = true)
        => Choices(ConvertStringArrayToString(list, stringify), weights, cumulativeWeights, k);
    
    /// <summary>
    /// "Return a k sized list of population elements chosen with replacement.<br/><br/>
    /// If the relative weights or cumulative weights are not specified,<br/>
    ///    the selections are made with equal probability."
    /// </summary>
    public string Choices(string list, string weights = "None", string cumulativeWeights = "None", string k = "1")
        => $"{randomRef}.choices({list}, weights={weights}, cum_weights={cumulativeWeights}, k={k})";

    public string ConvertStringArrayToString(string[] list, bool stringify)
        => $"[{string.Join(", ", stringify ? list : list.Select(s => $"\"{s}\""))}]";
}