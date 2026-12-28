using System.Runtime.Serialization;

namespace BH;

[DataContract]
internal sealed class Asset
{
	[DataMember(IsRequired = true)]
	public string name { get; set; }

	[DataMember]
	public string digest { get; set; }

	[DataMember]
	public string state { get; set; }

	[DataMember]
	public long size { get; set; }

	[DataMember]
	public string browser_download_url { get; set; }
}
