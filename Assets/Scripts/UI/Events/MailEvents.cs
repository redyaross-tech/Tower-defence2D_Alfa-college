using System.Collections.Generic;
using UnityEngine;

namespace UIToolkitDemo
{
    // ── Tab & mailbox navigation ──────────────────────────────────────────────
    public struct MailTabSelectedEvent       { public string TabName; }
    public struct MailboxUpdatedEvent        { public List<MailMessageSO> Messages; }

    // ── Message interaction ───────────────────────────────────────────────────
    public struct MailMarkedAsReadEvent      { public int Index; }
    public struct MailMessageSelectedEvent   { public int Index; }
    public struct ShowEmptyMailMessageEvent  { }
    public struct MailMessageShownEvent      { public MailMessageSO Message; }

    // ── Reward & delete ───────────────────────────────────────────────────────
    public struct MailRewardClaimedEvent     { public MailMessageSO Message; public Vector2 ScreenPos; }
    public struct MailDeleteClickedEvent     { }
    public struct MailMessageDeletedEvent    { public int Index; }
    public struct MailUndeleteClickedEvent   { public int Index; }
    public struct MailClaimRewardClickedEvent { public int Index; public Vector2 ScreenPos; }
}
