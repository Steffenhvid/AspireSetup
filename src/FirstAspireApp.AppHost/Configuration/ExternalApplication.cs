using System;
using System.Collections.Generic;
using System.Text;

namespace FirstAspireApp.AppHost.Configuration
{
    public class ExternalApplication
    {
        public const string Key = nameof(ExternalApplication);
        public string Name { get; init; } = default!;
        public string WorkingDirectory { get; init; } = default!;
        public string Project { get; init; } = default!;
        public int Port { get; init; }
        public string? DependsOn { get; init; }
    }
}
