namespace Home.Common.Messages
{
    public enum ActionItemChangeKind
    {
        Created,
        Updated,
        Deleted
    }

    /// <summary>
    /// Published by the Core each time an action item is created, updated or deleted.
    /// </summary>
    public sealed class ActionItemChangedMessage : BaseMessage
    {
        public const string TopicName = "actions.item.changed";

        public ActionItemChangedMessage() : base(TopicName)
        {
        }

        public string ItemId { get; set; }
        public string ListId { get; set; }
        public string OwnerUserId { get; set; }
        public ActionItemChangeKind Kind { get; set; }
    }
}
