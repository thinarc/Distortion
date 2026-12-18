namespace _Project.Develop.UI
{
    public static class TutorialDialogueText
    {
        public static string Get(int number) => GameText.Get($"tutorial.{number}");
    }
}
