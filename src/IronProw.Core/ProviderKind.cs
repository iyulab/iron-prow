namespace IronProw.Core;

/// <summary>Classifies an inference provider by deployment locus.</summary>
public enum ProviderKind
{
    /// <summary>Cloud provider (OpenAI, Anthropic, ...). Named for where it runs, not for its models: the top rung of a capability tier is called <c>frontier</c>.</summary>
    Cloud,
    /// <summary>LAN provider (GpuStack over the local network).</summary>
    Lan,
    /// <summary>In-process local inference (ONNX/DirectML).</summary>
    Local
}
