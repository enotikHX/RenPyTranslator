using RenPyTranslator.Data.Entities.Project;
using System.Collections.Generic;

namespace RenPyTranslator.Services;

public record ProjectOpenResult(
    ProjectInfoEntity Info,
    List<ProjectFileEntity> Files,
    List<string> AvailableLanguages
);
