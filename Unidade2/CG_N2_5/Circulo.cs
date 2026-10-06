using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;

namespace gcgcg
{
  internal class Circulo : Objeto
  {
    private const int TotalPontos = 72;
    private readonly double raio;

    public Circulo(Objeto _paiRef, ref char _rotulo) : this(_paiRef, ref _rotulo, 0.5)
    {
    }

    public Circulo(Objeto _paiRef, ref char _rotulo, double raio) : this(_paiRef, ref _rotulo, raio, new Ponto4D())
    {
    }

    public Circulo(Objeto _paiRef, ref char _rotulo, double raio, Ponto4D centro) : base(_paiRef, ref _rotulo)
    {
      PrimitivaTipo = PrimitiveType.Points;
      PrimitivaTamanho = 5;
      this.raio = raio;

      Atualizar(centro);
    }

    public void Atualizar(Ponto4D centro)
    {
      base.pontosLista.Clear();
      for (var i = 0; i < TotalPontos; i++)
      {
        double angulo = i * (360.0 / TotalPontos);
        Ponto4D ponto = Matematica.GerarPtosCirculo(angulo, raio);
        ponto.X += centro.X;
        ponto.Y += centro.Y;
        ponto.Z += centro.Z;
        base.pontosLista.Add(ponto);
      }

      base.ObjetoAtualizar();
    }

#if CG_DEBUG
    public override string ToString()
    {
      System.Console.WriteLine("__________________________________ \n");
      string retorno;
      retorno = "__ Objeto Circulo _ Tipo: " + PrimitivaTipo + " _ Tamanho: " + PrimitivaTamanho + "\n";
      retorno += base.ImprimeToString();
      return retorno;
    }
#endif
  }
}
