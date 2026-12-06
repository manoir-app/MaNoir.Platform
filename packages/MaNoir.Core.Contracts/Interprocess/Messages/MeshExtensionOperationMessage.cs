using System;
using System.Collections.Generic;
using System.Text;

namespace Home.Common.Messages
{

   
    public class MeshExtensionOperationMessage : BaseMessage
    {

        public const string TopicCreate = "system.extensions.create";
        public const string TopicInstall = "system.extensions.install";
        public const string TopicInstallStatus = "system.extensions.install.status";
        public const string TopicRestart = "system.extensions.restart";
        public const string TopicTerminate = "system.extensions.terminate";

        public MeshExtensionOperationMessage() : base(TopicRestart)
        {

        }

        public MeshExtensionOperationMessage(string messageTopic) : base(messageTopic)
        {
        }

        public string ExtensionId { get; set; }

        public string RepositoryUrl { get; set; }

        public string OperationId { get; set; }

        public string RequestedByUserId { get; set; }
    }

    public sealed class PluginInstallationResponse : MessageResponse
    {
        public string OperationId { get; set; }

        public string RepositoryUrl { get; set; }

        public string Status { get; set; }

        public string Message { get; set; }
    }

    public sealed class PluginInstallationStatusRequest : MeshExtensionOperationMessage
    {
        public PluginInstallationStatusRequest() : base(TopicInstallStatus)
        {
        }
    }

    /// <summary>Asks Gaia for the plugins its catalog offers; Refresh pulls the catalog repositories first.</summary>
    public sealed class PluginCatalogRequest : BaseMessage
    {
        public const string TopicCatalog = "system.extensions.catalog";

        public PluginCatalogRequest() : base(TopicCatalog)
        {
        }

        public bool Refresh { get; set; }
    }

    public sealed class PluginCatalogResponse : MessageResponse
    {
        public List<PluginCatalogEntry> Plugins { get; set; } = new List<PluginCatalogEntry>();

        public DateTimeOffset? SyncedAtUtc { get; set; }

        public string SyncError { get; set; }
    }

    /// <summary>One plugin of the catalog Gaia keeps, as listed before installation.</summary>
    public sealed class PluginCatalogEntry
    {
        public string PluginId { get; set; }

        public string RepositoryUrl { get; set; }

        public string DisplayName { get; set; }

        public string Description { get; set; }

        public string Publisher { get; set; }

        public string Version { get; set; }

        /// <summary>The catalog folder the plugin is published in (plugins/&lt;group&gt;/&lt;category&gt;/&lt;name&gt;).</summary>
        public string CatalogGroup { get; set; }

        public string Category { get; set; }

        public List<PluginCatalogContribution> AnnouncedContributions { get; set; } = new List<PluginCatalogContribution>();
    }

    public sealed class PluginCatalogContribution
    {
        public string Kind { get; set; }

        public Dictionary<string, string> Labels { get; set; } = new Dictionary<string, string>();
    }

    public sealed class PluginInstallationStatusResponse : MessageResponse
    {
        public string OperationId { get; set; }

        public string RepositoryUrl { get; set; }

        public string Status { get; set; }

        public string Step { get; set; }

        public string Message { get; set; }
    }
}
