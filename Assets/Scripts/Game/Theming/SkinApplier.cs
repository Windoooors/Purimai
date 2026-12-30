namespace Game.Theming
{
    public static class SkinApplier
    {
        public static void LoadSkin()
        {
            SkinRepository.ReloadActiveSkin();
        }
    }
}
