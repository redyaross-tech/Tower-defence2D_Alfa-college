using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UIToolkitDemo
{
    /// <summary>
    /// Presenter for simulated mail messages, feeding ScriptableObject data to the MailScreen.
    /// </summary>
    public class MailController : MonoBehaviour
    {
        const string k_InboxTabName = "tabs__inbox-tab";
        const string k_DeletedTabName = "tabs__deleted-tab";
        const string k_ResourcePath = "GameData/MailMessages";

        string m_SelectedTab;
        List<MailMessageSO> m_MailMessages = new List<MailMessageSO>();
        List<MailMessageSO> m_InboxMessages = new List<MailMessageSO>();
        List<MailMessageSO> m_DeletedMessages = new List<MailMessageSO>();

        void OnEnable()
        {
            EventBus<MailMarkedAsReadEvent>.Register(OnMarkedAsRead);
            EventBus<MailClaimRewardClickedEvent>.Register(OnClaimReward);
            EventBus<MailMessageDeletedEvent>.Register(OnDeleteMessage);
            EventBus<MailUndeleteClickedEvent>.Register(OnUndeleteMessage);

            EventBus<MailTabSelectedEvent>.Register(OnTabSelected);
            EventBus<MailMessageSelectedEvent>.Register(OnMessageSelected);
        }

        void OnDisable()
        {
            EventBus<MailMarkedAsReadEvent>.Deregister(OnMarkedAsRead);
            EventBus<MailClaimRewardClickedEvent>.Deregister(OnClaimReward);
            EventBus<MailMessageDeletedEvent>.Deregister(OnDeleteMessage);
            EventBus<MailUndeleteClickedEvent>.Deregister(OnUndeleteMessage);

            EventBus<MailTabSelectedEvent>.Deregister(OnTabSelected);
            EventBus<MailMessageSelectedEvent>.Deregister(OnMessageSelected);
        }

        void Start()
        {
            LoadMailMessages();

            m_SelectedTab = k_InboxTabName;
            UpdateView();
        }

        void LoadMailMessages()
        {
            m_MailMessages.Clear();

            m_MailMessages.AddRange(Resources.LoadAll<MailMessageSO>(k_ResourcePath));

            m_InboxMessages = m_MailMessages.Where(x => !x.IsDeleted).ToList();
            m_DeletedMessages = m_MailMessages.Where(x => x.IsDeleted).ToList();
        }

        // Show the mailboxes in the MailScreen interface
        void UpdateView()
        {
            m_InboxMessages = SortMailbox(m_InboxMessages);
            m_DeletedMessages = SortMailbox(m_DeletedMessages);

            UpdateMailboxByTab(m_SelectedTab);
            ShowMessage(0);
        }

        // Choose the mailbox (Inbox or Deleted) with a given tab name
        void UpdateMailboxByTab(string tabName)
        {
            if (tabName == k_InboxTabName)
            {
                EventBus<MailboxUpdatedEvent>.Raise(new MailboxUpdatedEvent { Messages = m_InboxMessages });
            }
            else if (tabName == k_DeletedTabName)
            {
                EventBus<MailboxUpdatedEvent>.Raise(new MailboxUpdatedEvent { Messages = m_DeletedMessages });
            }
            else
            {
                Debug.LogWarning($"[MailScreenController] UpdateMailboxByTab: invalid tab name {tabName}");
            }
        }

        // Order messages by validated Date property
        List<MailMessageSO> SortMailbox(List<MailMessageSO> originalList)
        {
            return originalList.OrderBy(x => x.Date).Reverse().ToList();
        }

        MailMessageSO GetInboxMessage(int index)    => GetMessageByIndex(m_InboxMessages, index);
        MailMessageSO GetDeletedMessage(int index)  => GetMessageByIndex(m_DeletedMessages, index);

        MailMessageSO GetMessageByIndex(List<MailMessageSO> selectedList, int index)
        {
            if (index < 0 || index >= selectedList.Count)
                return null;

            return selectedList[index];
        }

        void MarkMessageAsRead(int indexToRead)
        {
            MailMessageSO msgToRead = GetInboxMessage(indexToRead);

            if (msgToRead != null && msgToRead.IsNew)
                msgToRead.IsNew = false;
        }

        void DeleteMessage(int indexToDelete)
        {
            MailMessageSO msgToDelete = GetInboxMessage(indexToDelete);

            if (msgToDelete == null)
                return;

            msgToDelete.IsDeleted = true;
            m_DeletedMessages.Add(msgToDelete);
            m_InboxMessages.Remove(msgToDelete);

            UpdateView();
        }

        // Event-handling methods

        void OnDeleteMessage(MailMessageDeletedEvent evt)
        {
            DeleteMessage(evt.Index);
        }

        void OnUndeleteMessage(MailUndeleteClickedEvent evt)
        {
            MailMessageSO msgToUndelete = GetDeletedMessage(evt.Index);

            if (msgToUndelete == null)
                return;

            msgToUndelete.IsDeleted = false;
            m_DeletedMessages.Remove(msgToUndelete);
            m_InboxMessages.Add(msgToUndelete);

            UpdateView();
        }

        void OnClaimReward(MailClaimRewardClickedEvent evt)
        {
            MailMessageSO messageWithReward = GetInboxMessage(evt.Index);

            if (messageWithReward == null)
                return;

            EventBus<MailRewardClaimedEvent>.Raise(new MailRewardClaimedEvent { Message = messageWithReward, ScreenPos = evt.ScreenPos });

            messageWithReward.IsClaimed = true;
        }

        void OnMarkedAsRead(MailMarkedAsReadEvent evt)
        {
            MarkMessageAsRead(evt.Index);
        }

        void OnTabSelected(MailTabSelectedEvent evt)
        {
            m_SelectedTab = evt.TabName;
            UpdateView();
        }

        void OnMessageSelected(MailMessageSelectedEvent evt)
        {
            ShowMessage(evt.Index);
        }

        void ShowMessage(int index)
        {
            List<MailMessageSO> selectedList = (m_SelectedTab == k_InboxTabName) ? m_InboxMessages : m_DeletedMessages;

            MailMessageSO messageToShow = GetMessageByIndex(selectedList, index);

            if (messageToShow != null)
                EventBus<MailMessageShownEvent>.Raise(new MailMessageShownEvent { Message = messageToShow });
            else
                EventBus<ShowEmptyMailMessageEvent>.Raise(default);
        }
    }
}
