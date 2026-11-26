namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>Palabra con su posición (PDF con texto o resultado del OCR). Y crece hacia abajo.</summary>
    public readonly record struct PositionedWord(int Page, double X, double Y, double Width, string Text);
}
