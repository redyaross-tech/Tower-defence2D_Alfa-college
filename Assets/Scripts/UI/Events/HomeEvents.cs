using System.Collections.Generic;

namespace UIToolkitDemo
{
    public struct HomeMessageShownEvent  { public string Message; }
    public struct LevelInfoShownEvent    { public LevelSO Level; }
    public struct ChatWindowShownEvent   { public List<ChatSO> Chats; }
    public struct MainMenuExitedEvent    { }
    public struct PlayButtonClickedEvent { }
}
