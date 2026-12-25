using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;

namespace CSharpStyleCheck.Checks;

/// <summary>Одна перевірка одного правила над синтаксичним деревом файлу.</summary>
internal interface IStyleCheck
{
    public IEnumerable<Finding> Check(SourceFile file);
}
