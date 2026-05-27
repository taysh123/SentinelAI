using Detection.Domain.Interfaces;

namespace Detection.Domain.Context;

public sealed record DetectionContext(IWindowStateStore WindowStore);
