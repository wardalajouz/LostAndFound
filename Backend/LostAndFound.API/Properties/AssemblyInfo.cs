using System.Runtime.CompilerServices;

// Lets the tests check that internal database queries translate to SQL Server.
[assembly: InternalsVisibleTo("LostAndFound.API.Tests")]
