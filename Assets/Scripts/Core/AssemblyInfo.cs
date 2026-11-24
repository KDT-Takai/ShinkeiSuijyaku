using System.Runtime.CompilerServices;

// Tests may read the hidden layout to check reproducibility (FR-003). The Unity layer cannot.
[assembly: InternalsVisibleTo("MemoryMatch.Core.Tests")]
