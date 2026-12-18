using System.Text;

namespace CreepyUtil.Archipelago.WorldFactory;

public class PythonFactory
{
    private List<string> Imports = [];
    private List<IPythonObject> Objects = [];

    public PythonFactory AddImport(string import)
    {
        Imports.AddRange(import.ShredString());
        return this;
    }

    public PythonFactory AddImports(params string[] imports)
    {
        foreach (var import in imports) { AddImport(import); }
        return this;
    }

    public PythonFactory AddObject(IPythonObject? obj)
    {
        if (obj is null) return this;
        Objects.Add(obj);
        return this;
    }

    public PythonFactory AddObjects(params IPythonObject?[] objects)
    {
        Objects.AddRange(objects);
        return this;
    }

    public string GetText()
    {
        StringBuilder sb = new();
        if (Imports.Count != 0)
        {
            foreach (var import in Imports) { sb.Append(import).Append('\n'); }
            sb.Append('\n');
        }

        sb.Append(string.Join("\n\n", Objects.Select(obj => obj.GetText())));

        return sb.ToString();
    }
}

public class PythonClassFactory(string className) : IPythonObject
{
    private string Name = className;
    private List<string> Parameters = [];
    private List<string> Comment = [];
    private List<string> Decorators = [];

    private List<PythonClassFactory> Classes = [];
    private List<IPythonVariable> Variables = [];
    private List<IPythonObject> Methods = [];

    public PythonClassFactory AddDecorator(string decorator)
    {
        Decorators.Add(decorator);
        return this;
    }

    public PythonClassFactory AddDecorators(params string[] decorator)
    {
        Decorators.AddRange(decorator);
        return this;
    }

    public PythonClassFactory AddParameter(params string[] parameter)
    {
        Parameters.AddRange(parameter);
        return this;
    }

    public PythonClassFactory AddComment(string comment)
    {
        Comment.AddRange(comment.ShredString());
        return this;
    }

    public PythonClassFactory AddComment(params string[] comment)
    {
        foreach (var commentLine in comment) { AddComment(commentLine); }
        return this;
    }

    public PythonClassFactory AddClass(PythonClassFactory pyClass)
    {
        Classes.Add(pyClass);
        return this;
    }

    public PythonClassFactory AddClasses(params PythonClassFactory[] pyClasses)
    {
        Classes.AddRange(pyClasses);
        return this;
    }

    public PythonClassFactory AddVariable(IPythonVariable variable)
    {
        Variables.Add(variable);
        return this;
    }

    public PythonClassFactory AddVariables(params IPythonVariable[] variables)
    {
        Variables.AddRange(variables);
        return this;
    }

    public PythonClassFactory AddMethod<T>(MethodFactoryType<T>? method) where T : MethodFactoryType<T>
    {
        if (method is null) return this;
        Methods.Add(method);
        return this;
    }

    public PythonClassFactory AddMethods(params IPythonObject?[] methods)
    {
        Methods.AddRange(methods.Where(method => method is not null)!);
        return this;
    }

    public string GetText(int indentLevel = 0)
    {
        StringBuilder sb = new();

        if (Decorators.Count != 0)
        {
            Decorators.ForEach(decorator => sb.Append(decorator));
            sb.Append('\n');
        }

        sb.Append("\t".Repeat(indentLevel)).Append("class ").Append(Name).Append('(')
          .Append(string.Join(", ", Parameters)).Append("):\n");

        if (Comment.Count != 0)
        {
            var commentIndent = "\t".Repeat(indentLevel + 1);
            sb.Append(commentIndent).Append("\"\"\"");
            foreach (var line in Comment) sb.Append('\n').Append(commentIndent).Append(line);

            sb.Append('\n').Append(commentIndent).Append("\"\"\"\n");
        }

        if (Variables.Count == 0 && Methods.Count == 0 && Classes.Count == 0 && Comment.Count == 0)
        {
            sb.Append('\t'.Repeat(indentLevel + 1)).Append("pass");
            return sb.ToString();
        }

        if (Classes.Count != 0)
        {
            foreach (var pyClass in Classes) sb.Append(pyClass.GetText(indentLevel + 1)).Append("\n\n");
        }

        if (Variables.Count != 0)
        {
            foreach (var variable in Variables) sb.Append(variable.GetVariable(indentLevel + 1)).Append('\n');
            if (Methods.Count != 0) sb.Append('\n');
        }

        sb.Append(string.Join("\n\n", Methods.Select(m => m.GetText(indentLevel + 1))));

        return sb.ToString();
    }
}

public class MethodFactory(string methodName) : MethodFactoryType<MethodFactory>(methodName);

public class MethodFactoryType<T>(string methodName) : TCodeBlockFactory<T> where T : MethodFactoryType<T>
{
    private string MethodName = methodName;
    private List<string> Parameters = [];
    private string Return = ""; // not needed, just there because

    public T AddParam(string param)
    {
        Parameters.Add(param);
        return (T)this;
    }

    public T AddParams(params string[] param)
    {
        Parameters.AddRange(param);
        return (T)this;
    }

    public T SetReturn(string retrn)
    {
        Return = retrn;
        return (T)this;
    }

    public string GetMethod(int indentLevel = 0)
    {
        StringBuilder sb = new();
        var indent = '\t'.Repeat(indentLevel);

        sb.Append(indent).Append("def ").Append(MethodName).Append('(').Append(string.Join(", ", Parameters))
          .Append(')');

        if (Return is not "") { sb.Append(" -> ").Append(Return); }

        sb.Append(":\n").Append(GetBlock(indentLevel + 1));

        return sb.ToString();
    }

    public override string GetText(int indentLevel = 0) => GetMethod(indentLevel);
}

public class ForLoopFactory(string variable, string collection) : TCodeBlockFactory<ForLoopFactory>
{
    public string GetFor(int indentLevel = 0)
    {
        return $"{'\t'.Repeat(indentLevel)}for {variable} in {collection}:\n{GetBlock(indentLevel + 1)}";
    }

    public override string GetText(int indentLevel = 0) => GetFor(indentLevel);
}

public class IfFactory(string condition) : TCodeBlockFactory<IfFactory>
{
    private List<ElifFactory> ElIfs = [];
    private CodeBlockFactory? Else;

    public IfFactory AddElseIf(ElifFactory factory)
    {
        ElIfs.Add(factory);
        return this;
    }

    public IfFactory SetElse(CodeBlockFactory factory)
    {
        Else = factory;
        return this;
    }

    public string GetIf(int indentLevel = 0)
    {
        StringBuilder sb = new();
        var indent = '\t'.Repeat(indentLevel);

        sb.Append(indent).Append("if ").Append(condition).Append(":\n").Append(GetBlock(indentLevel + 1));

        foreach (var elIfBlock in ElIfs) sb.Append('\n').Append(elIfBlock.GetText(indentLevel));

        if (Else is not null) sb.Append('\n').Append(indent).Append("else:\n").Append(Else.GetText(indentLevel + 1));

        return sb.ToString();
    }

    public override string GetText(int indentLevel = 0) => GetIf(indentLevel);
}

public class ElifFactory(string condition) : TCodeBlockFactory<ElifFactory>
{
    public string GetIf(int indentLevel = 0)
    {
        StringBuilder sb = new();
        sb.Append('\t'.Repeat(indentLevel)).Append("elif ").Append(condition).Append(":\n")
          .Append(GetBlock(indentLevel + 1));
        return sb.ToString();
    }

    public override string GetText(int indentLevel = 0) => GetIf(indentLevel);
}

public class MatchFactory(string switchStatement) : TCodeBlockFactory<MatchFactory>
{
    private Dictionary<string, CodeBlockFactory> Cases = [];

    public MatchFactory AddCase(string @case, CodeBlockFactory blockFactory)
    {
        Cases[@case] = blockFactory;
        return this;
    }

    public string GetMatch(int indentLevel = 0)
    {
        if (Cases.Count == 0) return "";

        StringBuilder sb = new();
        var indent = '\t'.Repeat(indentLevel);
        var indent1 = '\t'.Repeat(indentLevel + 1);

        sb.Append(indent).Append("match ").Append(switchStatement).Append(":\n");

        if (Cases.Count == 0) sb.Append(indent1).Append("pass");
        else
        {
            foreach (var kv in Cases)
            {
                sb.Append(indent1).Append("case ").Append(kv.Key).Append(":\n")
                  .Append(kv.Value.GetText(indentLevel + 2))
                  .Append('\n');
            }
        }

        return sb.ToString();
    }

    public override string GetText(int indentLevel = 0) => GetMatch(indentLevel);
}

public class TryCatchFactory : TCodeBlockFactory<TryCatchFactory>
{
    private List<(string, CodeBlockFactory)> Excepts = [];
    private CodeBlockFactory? Else;
    private CodeBlockFactory? Finally;

    public TryCatchFactory AddException(CodeBlockFactory factory, string exception = "")
    {
        Excepts.Add((exception, factory));
        return this;
    }

    public TryCatchFactory SetElse(CodeBlockFactory factory)
    {
        Else = factory;
        return this;
    }

    public TryCatchFactory SetFinally(CodeBlockFactory factory)
    {
        Finally = factory;
        return this;
    }

    public string GetTryCatch(int indentLevel = 0)
    {
        if (Excepts.Count == 0) throw new ArgumentException("Try/Catch missing Except Block");

        StringBuilder sb = new();
        var indent = '\t'.Repeat(indentLevel);

        sb.Append(indent).Append("try:\n").Append(GetBlock(indentLevel + 1)).Append('\n');

        foreach (var (exception, block) in Excepts)
        {
            sb.Append(exception is "" ? "except:\n" : $"except {exception}:\n").Append(block.GetBlock(indentLevel + 1))
              .Append('\n');
        }

        if (Else is not null)
        {
            sb.Append('\n').Append(indent).Append("else:\n").Append(Else.GetText(indentLevel + 1));
        }

        if (Finally is not null)
        {
            sb.Append('\n').Append(indent).Append("finally:\n").Append(Finally.GetText(indentLevel + 1));
        }

        return sb.ToString();
    }

    public override string GetText(int indentLevel = 0) => GetTryCatch(indentLevel);
}

public class CodeBlockFactory : TCodeBlockFactory<CodeBlockFactory>
{
    public static implicit operator CodeBlockFactory(string code) => new CodeBlockFactory().AddCode(code);
    public static implicit operator string(CodeBlockFactory block) => block.GetText();
}

public class TCodeBlockFactory<T> : IPythonObject where T : TCodeBlockFactory<T>
{
    private List<string> CodeLines = [];

    public T AddCode(string code)
    {
        CodeLines.AddRange(code.ShredString());
        return (T)this;
    }

    public T AddCode(IPythonObject obj)
    {
        AddCode(obj.GetText());
        return (T)this;
    }

    public T AddCode(CodeBlockFactory codeBlock)
    {
        AddCode(codeBlock.GetText());
        return (T)this;
    }

    public T AddNewLine()
    {
        CodeLines.Add("");
        return (T)this;
    }

    public T AddCode(params string[] code)
    {
        foreach (var line in code) { AddCode(line); }

        return (T)this;
    }

    public T Throw(string errorType, string errorInfo, bool stringify = true)
    {
        AddCode($"raise {errorType}({errorInfo.ToStringify(stringify)})");
        return (T)this;
    }

    public string GetBlock(int indentLevel = 0)
    {
        StringBuilder sb = new();
        var indent = '\t'.Repeat(indentLevel);

        sb.Append(indent).Append(CodeLines.Count == 0 ? "pass" : string.Join($"\n{indent}", CodeLines));

        return sb.ToString();
    }

    public virtual string GetText(int indentLevel = 0) => GetBlock(indentLevel);
    public override string ToString() => GetText();
}

public class Comment(string text) : IPythonObject
{
    public string GetText(int indentLevel = 0) => $"# {text}";
}

public class Variable(string name, string value = "", string type = "") : PythonVariable<string>(name, value, type)
{
    public override bool HasValue(string value) => value is not "";
    public override void AddValue(string value, int indentLevel, StringBuilder sb) => sb.Append(value);
}

public class StringMap(string name, Dictionary<string, string>? value = null, string type = "")
    : MappedVariable<string, string>(name, value, type)
{
    public override string ParseKey(string key) => key.Surround('"');
    public override string ParseValue(string value) => value.Surround('"');
}

public class StringArrayMap(string name, Dictionary<string, string[]>? value = null, string type = "")
    : MappedVariable<string, string[]>(name, value, type)
{
    public override string ParseKey(string key) => key.Surround('"');
    public override string ParseValue(string[] value) => $"[{string.Join(", ", value.Select(s => s.Surround('"')))}]";
}

public class StringArray(string name, IEnumerable<string>? value = null, string type = "", bool stringify = true)
    : ListedVariable<string>(name, value, type)
{
    public override string ParseValue(string value) => value.ToStringify(stringify);
}

public class StringDoubleArray(string name, IEnumerable<IEnumerable<string>>? value = null, string type = "")
    : ListedVariable<IEnumerable<string>>(name, value, type)
{
    public override string ParseValue(IEnumerable<string> value)
        => $"[{string.Join(", ", value.Select(s => s.Surround('"')))}]";
}

public class MappedVariable<TKey, TValue>(string name, Dictionary<TKey, TValue>? value = null, string type = "")
    : ListedVariable<KeyValuePair<TKey, TValue>>(name, value, type) where TKey : notnull
{
    public override char[] StartEndChars { get; } = ['{', '}'];

    public override string ParseValue(KeyValuePair<TKey, TValue> value)
        => $"{ParseKey(value.Key)}: {ParseValue(value.Value)}";

    public virtual string ParseKey(TKey key) => key.ToString()!;
    public virtual string ParseValue(TValue value) => value!.ToString()!;
}

public class ListedVariableAsMappedVariable<T>(string name, IEnumerable<T>? value = null, string type = "")
    : ListedVariable<T?>(name, value, type)
{
    public override char[] StartEndChars { get; } = ['{', '}'];
}

public class ListedVariable<T>(string name, IEnumerable<T>? value = null, string type = "")
    : PythonVariable<IEnumerable<T>?>(name, value, type)
{
    public IEnumerable<T> Data = value;
    public virtual char[] StartEndChars { get; } = ['[', ']'];

    public override bool HasValue(IEnumerable<T>? value) => value is not null;

    public override void AddValue(IEnumerable<T>? value, int indentLevel, StringBuilder sb)
    {
        if (!value.Any())
        {
            sb.Append("[]");
            return;
        }

        var indent = '\t'.Repeat(indentLevel);
        var innerIndent = '\t'.Repeat(indentLevel + 1);

        sb.Append(StartEndChars[0]).Append('\n').Append(innerIndent)
          .Append(string.Join($",\n{innerIndent}", value.Select(ParseValue)))
          .Append('\n').Append(indent).Append(StartEndChars[1]);
    }

    public virtual string ParseValue(T value) => value.ToString();

}

public readonly struct StringCollection(string[] items, bool stringify = true) : ICollection
{
    public readonly string[] Items = items;
    public readonly bool Stringify = stringify;

    public string GetText() => $"[{string.Join(", ", stringify ? Items.Select(s => s.Surround('"')) : Items)}]";
}

public readonly struct Collection(string collection) : ICollection
{
    public string GetText() => collection;
}

public abstract class PythonVariable<T>(string name, T value, string type = "") : IPythonVariable
{
    public string GetVariable(int indentLevel = 0)
    {

        StringBuilder sb = new();
        sb.Append('\t'.Repeat(indentLevel)).Append(name);

        if (type is not "") { sb.Append(": ").Append(type); }

        if (!HasValue(value)) return sb.ToString();
        sb.Append(" = ");
        AddValue(value, indentLevel, sb);

        return sb.ToString();
    }

    public abstract bool HasValue(T value);
    public abstract void AddValue(T value, int indentLevel, StringBuilder sb);

    public string GetText(int indentLevel = 0) => GetVariable(indentLevel);
    public override string ToString() => GetText();
}

public interface IPythonVariable : IPythonObject
{
    public string GetVariable(int indentLevel = 0);
}

public interface ICollection
{
    public string GetText();
};

public interface IPythonObject
{
    public string GetText(int indentLevel = 0);
}