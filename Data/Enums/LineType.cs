namespace RenPyTranslator.Data.Enums;

public enum LineType
{
    // 0: Служебные и неразобранные строки
    Miscellaneous = 0,

    // 10-19: Контент перевода (редактируемые данные в файлах локализации)
    DialogueLine = 10,
    UIPairOld = 11,
    UIPairNew = 12,

    // 20-29: Заголовки блоков локализации (каталог tl/)
    TranslateDialogueHeader = 20,
    TranslateStringsHeader = 21,
    TranslatePythonHeader = 22,
    TranslateStyleHeader = 23,

    // 30-39: Содержимое служебных блоков локализации (tl/)
    TranslatePythonContent = 30,
    TranslateStyleContent = 31,

    // 100+: Конструкции исходных скриптов игры
    VariableAssign = 100,
    LabelDeclare = 110,
    ScreenDeclare = 120
}
