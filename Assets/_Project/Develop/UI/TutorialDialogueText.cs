using UnityEngine.Localization.Settings;

namespace _Project.Develop.UI
{
    // Reference copy: Sprites/_Examples/Tutorial/!tutorialText.docx.
    // The editing lines follow the current game order rather than the old mockups.
    public static class TutorialDialogueText
    {
        private const string Important = "<color=#081661>";
        private const string End = "</color>";

        public static string Get(int number)
        {
            var locale = LocalizationSettings.SelectedLocale;
            return locale == null || locale.Identifier.Code.StartsWith("ru") ? Russian(number) : English(number);
        }

        private static string Russian(int number) => number switch
        {
            1 => "Вот чёрт. Мне нужно срочно собрать фотоархив семьи Куркиных до утра, в редакции уже ругаются...",
            2 => "Лампочка перегорела. Ну конечно. Самое время. Ладно, уличный фонарь, сегодня ты спасёшь меня от увольнения.",
            3 => "Пока я работаю, следует держать " + Important + "окно открытым" + End + ". Ужасные обстоятельства.",
            4 => "Мне следует иногда отвлекаться от работы и " + Important + "проверять окно" + End + ". Если увижу что-то странное, тут же " + Important + "закрою штору" + End + " на пару секунд.",
            5 => "Ну, пора за работу! Нужно закончить до 6 утра.",
            6 => "Сначала " + Important + "щётка" + End + ", потом " + Important + "клячка" + End + " и " + Important + "защитный слой" + End + ".",
            7 => "Переверну фото и " + Important + "сверю дату" + End + " со списком.",
            8 => Important + "Зачеркну" + End + " нужную строку в списке.",
            9 => "Дата совпала? Фото в " + Important + "архив" + End + ". Нет — в " + Important + "ящик" + End + ".",
            11 => "Моя комната пугает меня. Она похожа на гроб.",
            12 => "И меня беспокоит постоянное дурное предчувствие... Всё-таки следует иногда отвлекаться от работы и " + Important + "смотреть в окно" + End + ". Мало ли что.",
            13 => "Ну, за работу! Нужно успеть выполнить норму до 6 утра и не сойти с ума без света. Делов-то...",
            _ => throw new System.ArgumentOutOfRangeException(nameof(number))
        };

        private static string English(int number) => number switch
        {
            1 => "Damn. I need to put together the Kurkin family photo archive by morning. The editors are already complaining...",
            2 => "The bulb has burned out. Of course. Perfect timing. All right, streetlight, tonight you're saving my job.",
            3 => "While I'm working, I need to " + Important + "keep the window open" + End + ". What awful circumstances.",
            4 => "I should take breaks from work and " + Important + "check the window" + End + ". If I see anything strange, I'll " + Important + "close the curtains" + End + " for a couple of seconds.",
            5 => "Well, time to get to work! I need to finish by 6 a.m.",
            6 => Important + "Brush" + End + " first, then the " + Important + "kneaded eraser" + End + " and a " + Important + "protective coat" + End + ".",
            7 => "I'll flip the photo and " + Important + "check the date" + End + " against the list.",
            8 => "I'll " + Important + "cross off" + End + " the matching entry.",
            9 => "Date matches? " + Important + "Archive" + End + " the photo. Otherwise, put it in the " + Important + "drawer" + End + ".",
            11 => "My room scares me. It looks like a coffin.",
            12 => "And I can't shake this feeling of dread... I really should take breaks from work and " + Important + "look out the window" + End + ". Just in case.",
            13 => "Right, back to work! I need to finish my quota by 6 a.m. without losing my mind in the dark. Easy enough...",
            _ => throw new System.ArgumentOutOfRangeException(nameof(number))
        };
    }
}
