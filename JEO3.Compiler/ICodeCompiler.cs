using System.Reflection;
public interface ICodeCompiler
{
    Assembly Compile(string code);
}