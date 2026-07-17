public class CameraResult
{
    // Flaga sygnalizuje, czy obraz wygląda na pochodzący z uszkodzonej kamery.
    public bool IsBroken { get; set; }

    // Poziom korków jest zwracany jako enum, żeby wynik był łatwy do dalszego użycia w kodzie.
    public TrafficCongestionLevel TrafficCongestionLevel { get; set; }

    // Analiza tekstowa przechowuje uzasadnienie decyzji modelu.
    public string Analysis { get; set; }
}