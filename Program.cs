using Microsoft.AspNetCore.SignalR.Client;
using Spectre.Console;
using MoviesApp.Shared.DTOs;
using System.Net.Http.Json;

class Program
{
    private static readonly HttpClient http = new() { BaseAddress = new Uri("https://localhost:7003") };

    static async Task Main()
    {
        // Connect to your hub
        var connection = new HubConnectionBuilder()
            .WithUrl("https://localhost:7003/moviehub")
            .WithAutomaticReconnect()
            .Build();

        var table = new Table().BorderColor(Color.Blue);
        table.AddColumn("[yellow]ID[/]");
        table.AddColumn("[green]Title[/]");
        table.AddColumn("[cyan]Genre[/]");
        table.AddColumn("[magenta]Release Date[/]");
        table.AddColumn("[white]Box Office ($M)[/]");

        var movies = new Dictionary<int, MovieDto>();

        // SignalR event handlers
        connection.On<List<MovieDto>>("AllMovies", (allMovies) =>
        {
            movies.Clear();
            foreach (var movie in allMovies)
                movies[movie.Id] = movie;
        });

        connection.On<MovieDto>("MovieCreated", (movie) =>
        {
            movies[movie.Id] = movie;
        });

        connection.On<MovieDto>("MovieUpdated", (movie) =>
        {
            movies[movie.Id] = movie;
        });

        connection.On<int>("MovieDeleted", (id) =>
        {
            movies.Remove(id);
        });

        await connection.StartAsync();
        AnsiConsole.MarkupLine("[bold green]Connected to MovieHub![/]");

        // Main UI loop
        while (true)
        {
            Console.Clear();
            DisplayMovieTable(movies.Values);

            var action = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[yellow]Choose an action:[/]")
                    .AddChoices("Create", "Update", "Delete", "Refresh", "Exit"));

            switch (action)
            {
                case "Create":
                    await CreateMovie();
                    break;
                case "Update":
                    await UpdateMovie();
                    break;
                case "Delete":
                    await DeleteMovie();
                    break;
                case "Refresh":
                    // Re-fetch manually if needed
                    var freshMovies = await http.GetFromJsonAsync<List<MovieDto>>("api/movies");
                    if (freshMovies != null)
                    {
                        movies.Clear();
                        foreach (var movie in freshMovies)
                            movies[movie.Id] = movie;
                    }
                    break;
                case "Exit":
                    return;
            }
        }
    }

    private static void DisplayMovieTable(IEnumerable<MovieDto> movies)
    {
        var table = new Table().BorderColor(Color.Blue);
        table.AddColumn("[yellow]ID[/]");
        table.AddColumn("[green]Title[/]");
        table.AddColumn("[cyan]Genre[/]");
        table.AddColumn("[magenta]Release Date[/]");
        table.AddColumn("[white]Box Office ($M)[/]");

        foreach (var movie in movies.OrderBy(m => m.Id))
        {
            table.AddRow(
                movie.Id.ToString(),
                $"[bold]{movie.Title}[/]",
                movie.Genre,
                movie.ReleaseDate.ToShortDateString(),
                movie.BoxOfficeSales?.ToString("N2") ?? "—"
            );
        }

        AnsiConsole.Write(table);
    }

    private static async Task CreateMovie()
    {
        var title = AnsiConsole.Ask<string>("Enter [green]title[/]:");
        var genre = AnsiConsole.Ask<string>("Enter [green]genre[/]:");
        var date = AnsiConsole.Ask<DateTime>("Enter [green]release date[/] (yyyy-mm-dd):");
        var sales = AnsiConsole.Ask<decimal?>("Enter [green]box office sales[/] (optional):", defaultValue: null);

        var dto = new CreateMovieDto
        {
            Title = title,
            Genre = genre,
            ReleaseDate = date,
            BoxOfficeSales = sales
        };

        var response = await http.PostAsJsonAsync("api/movies", dto);
        if (response.IsSuccessStatusCode)
            AnsiConsole.MarkupLine("[bold green]Movie created successfully![/]");
        else
            AnsiConsole.MarkupLine($"[red]Failed to create movie: {response.StatusCode}[/]");
        await Task.Delay(1000);
    }

    private static async Task UpdateMovie()
    {
        var id = AnsiConsole.Ask<int>("Enter [yellow]movie ID[/] to update:");
        var title = AnsiConsole.Ask<string>("Enter new [green]title[/]:");
        var genre = AnsiConsole.Ask<string>("Enter new [green]genre[/]:");
        var date = AnsiConsole.Ask<DateTime>("Enter new [green]release date[/] (yyyy-mm-dd):");
        var sales = AnsiConsole.Ask<decimal?>("Enter new [green]box office sales[/] (optional):", defaultValue: null);

        var dto = new UpdateMovieDto
        {
            Title = title,
            Genre = genre,
            ReleaseDate = date,
            BoxOfficeSales = sales
        };

        var response = await http.PutAsJsonAsync($"api/movies/{id}", dto);
        if (response.IsSuccessStatusCode)
            AnsiConsole.MarkupLine("[bold yellow]Movie updated successfully![/]");
        else
            AnsiConsole.MarkupLine($"[red]Failed to update movie: {response.StatusCode}[/]");
        await Task.Delay(1000);
    }

    private static async Task DeleteMovie()
    {
        var id = AnsiConsole.Ask<int>("Enter [red]movie ID[/] to delete:");
        var response = await http.DeleteAsync($"api/movies/{id}");
        if (response.IsSuccessStatusCode)
            AnsiConsole.MarkupLine("[bold red]Movie deleted successfully![/]");
        else
            AnsiConsole.MarkupLine($"[red]Failed to delete movie: {response.StatusCode}[/]");
        await Task.Delay(1000);
    }
}
