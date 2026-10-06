using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;

namespace gcgcg
{
  internal class Spline : Objeto
  {
    private int ptoSelecionado = 0;
    private char rotuloAtual;
    private readonly int splineQtdPtoMax = 10;
    private int splineQtdPto = 10;
    private double[,] matrizPeso;

    private readonly Ponto4D[] ptosControleIniciais =
    [
      new Ponto4D(0.5, -0.5),
      new Ponto4D(0.5, 0.5),
      new Ponto4D(-0.5, 0.5),
      new Ponto4D(-0.5, -0.5)
    ];
    private readonly Ponto[] pontosControle = new Ponto[4];
    private readonly SegReta[] poliedroControle = new SegReta[3];

    private readonly Shader _shaderBranca = new("Shaders/shader.vert", "Shaders/shaderBranca.frag");
    private readonly Shader _shaderVermelha = new("Shaders/shader.vert", "Shaders/shaderVermelha.frag");
    private readonly Shader _shaderCiano = new("Shaders/shader.vert", "Shaders/shaderCiano.frag");

    public Spline(Objeto _paiRef, ref char _rotulo) : base(_paiRef, ref _rotulo)
    {
      PrimitivaTipo = PrimitiveType.LineStrip;
      PrimitivaTamanho = 1;
      ShaderObjeto = new Shader("Shaders/shader.vert", "Shaders/shaderAmarela.frag");

      rotuloAtual = _rotulo;
      PoliedroControle();
      PontosControle();
      _rotulo = rotuloAtual;

      BezierMatrizPeso();
      Atualizar();
    }

    public void SplineQtdPto(int inc)
    {
      if (splineQtdPto + inc < 1 || splineQtdPto + inc > splineQtdPtoMax)
        return;

      splineQtdPto += inc;
      BezierMatrizPeso();
      Atualizar();
    }

    // Pesos de Bernstein da Bézier cúbica: B(t) = (1-t)³P0 + 3t(1-t)²P1 + 3t²(1-t)P2 + t³P3
    private void BezierMatrizPeso()
    {
      matrizPeso = new double[splineQtdPto + 1, 4];
      for (int i = 0; i <= splineQtdPto; i++)
      {
        double t = (double)i / splineQtdPto;
        double u = 1 - t;
        matrizPeso[i, 0] = u * u * u;
        matrizPeso[i, 1] = 3 * t * u * u;
        matrizPeso[i, 2] = 3 * t * t * u;
        matrizPeso[i, 3] = t * t * t;
      }
    }

    private void PontosControle()
    {
      for (int i = 0; i < pontosControle.Length; i++)
      {
        pontosControle[i] = new Ponto(this, ref rotuloAtual, ptosControleIniciais[i])
        {
          ShaderObjeto = (i == ptoSelecionado) ? _shaderVermelha : _shaderBranca
        };
      }
    }

    private void PoliedroControle()
    {
      for (int i = 0; i < poliedroControle.Length; i++)
      {
        poliedroControle[i] = new SegReta(this, ref rotuloAtual, ptosControleIniciais[i], ptosControleIniciais[i + 1])
        {
          ShaderObjeto = _shaderCiano
        };
      }
    }

    public void Atualizar()
    {
      for (int i = 0; i < poliedroControle.Length; i++)
      {
        poliedroControle[i].PontosAlterar(pontosControle[i].PontosId(0), 0);
        poliedroControle[i].PontosAlterar(pontosControle[i + 1].PontosId(0), 1);
      }

      base.pontosLista.Clear();
      for (int i = 0; i <= splineQtdPto; i++)
      {
        Ponto4D pto = new();
        for (int j = 0; j < pontosControle.Length; j++)
        {
          pto.X += matrizPeso[i, j] * pontosControle[j].PontosId(0).X;
          pto.Y += matrizPeso[i, j] * pontosControle[j].PontosId(0).Y;
        }
        base.pontosLista.Add(pto);
      }
      base.ObjetoAtualizar();
    }

    public void AtualizarSpline(Ponto4D ptoInc, bool proximo)
    {
      if (proximo)
      {
        pontosControle[ptoSelecionado].ShaderObjeto = _shaderBranca;
        ptoSelecionado = (ptoSelecionado + 1) % pontosControle.Length;
        pontosControle[ptoSelecionado].ShaderObjeto = _shaderVermelha;
      }
      else
      {
        Ponto ponto = pontosControle[ptoSelecionado];
        ponto.PontosAlterar(ponto.PontosId(0) + ptoInc, 0);
        Atualizar();
      }
    }

#if CG_DEBUG
    public override string ToString()
    {
      System.Console.WriteLine("__________________________________ \n");
      string retorno;
      retorno = "__ Objeto Spline _ Tipo: " + PrimitivaTipo + " _ Tamanho: " + PrimitivaTamanho + " _ QtdPto: " + splineQtdPto + "\n";
      retorno += base.ImprimeToString();
      return retorno;
    }
#endif

  }
}
