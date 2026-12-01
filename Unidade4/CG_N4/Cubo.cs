//https://github.com/mono/opentk/blob/main/Source/Examples/Shapes/Old/Cube.cs

using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System.Collections.Generic;

namespace gcgcg
{
  // Cubo.cs do CG_N4_Exemplo com os ajustes da Unidade 4. Ajustes que fizemos:
  //
  // [AJUSTE 1] PrimitiveType.TriangleFan -> PrimitiveType.Triangles
  //   Com TriangleFan os 24 pontos viravam UM leque so, saindo do vertice 0, entao as faces
  //   saiam erradas. Agora cada face vira 2 triangulos (36 pontos no total).
  //
  // [AJUSTE 2] Ordem dos vertices de cada face
  //   Todas as faces comecam no canto inferior esquerdo (olhando a face de fora) e seguem no
  //   sentido anti-horario: inf. esq., inf. dir., sup. dir., sup. esq. O sentido anti-horario
  //   e o que o GL.Enable(EnableCap.CullFace) considera "frente". Comecar sempre no mesmo canto
  //   faz a foto ficar de pe em todas as faces (fundo, esquerda e baixo comecavam em outro canto
  //   e a foto ia ficar girada 90 graus).
  //
  // [AJUSTE 3] O comentario da face "0, 3, 7, 4" dizia "Face direita", mas ela e a ESQUERDA (x = -1).
  //
  // [AJUSTE 4] Normal e coordenada de textura
  //   O Objeto da CG_Biblioteca so manda a posicao dos vertices para a placa (location 0).
  //   Para textura e iluminacao precisa tambem da normal e da coordenada de textura (u, v),
  //   entao o Cubo monta um VBO proprio com 8 floats por vertice:
  //     posicao (location 0) | normal (location 1) | textura (location 2)
  //   Os pontos continuam na pontosLista do Objeto, assim a BBox, o grafo de cena e as
  //   transformacoes da biblioteca (MatrizTranslacaoXYZ, MatrizRotacao...) continuam valendo.
  //
  // [AJUSTE 5] ToString estava dentro de "#if CG_Debug", mas a diretiva definida no .csproj e
  //   CG_DEBUG, entao a tecla P imprimia so "gcgcg.Cubo".
  internal class Cubo : Objeto
  {
    Ponto4D[] vertices;

    // [AJUSTE 4]
    private readonly List<float> dados = [];
    private int _vertexBufferObject_cubo;
    private int _vertexArrayObject_cubo;

    // se Textura for null o cubo e pintado com a Cor
    public Texture Textura { get; set; }
    public Texture TexturaEspecular { get; set; }
    public Vector3 Cor { get; set; } = new Vector3(1.0f, 1.0f, 1.0f);

    public Cubo(Objeto _paiRef, ref char _rotulo) : base(_paiRef, ref _rotulo)
    {
      PrimitivaTipo = PrimitiveType.Triangles;   // [AJUSTE 1] era TriangleFan
      PrimitivaTamanho = 10;

      vertices = new Ponto4D[]
      {
        new Ponto4D(-1.0f, -1.0f,  1.0f),   // 0
        new Ponto4D( 1.0f, -1.0f,  1.0f),   // 1
        new Ponto4D( 1.0f,  1.0f,  1.0f),   // 2
        new Ponto4D(-1.0f,  1.0f,  1.0f),   // 3
        new Ponto4D(-1.0f, -1.0f, -1.0f),   // 4
        new Ponto4D( 1.0f, -1.0f, -1.0f),   // 5
        new Ponto4D( 1.0f,  1.0f, -1.0f),   // 6
        new Ponto4D(-1.0f,  1.0f, -1.0f)    // 7
      };

      // 0, 1, 2, 3 Face da frente (z+)
      Face(0, 1, 2, 3, new Vector3(0, 0, 1));

      // 3, 2, 6, 7 Face de cima (y+)
      Face(3, 2, 6, 7, new Vector3(0, 1, 0));

      // 4, 7, 6, 5 Face do fundo (z-)  [AJUSTE 2] agora 5, 4, 7, 6
      Face(5, 4, 7, 6, new Vector3(0, 0, -1));

      // 0, 3, 7, 4 Face esquerda (x-)  [AJUSTE 3] estava "Face direita"  [AJUSTE 2] agora 4, 0, 3, 7
      Face(4, 0, 3, 7, new Vector3(-1, 0, 0));

      // 0, 4, 5, 1 Face de baixo (y-)  [AJUSTE 2] agora 4, 5, 1, 0
      Face(4, 5, 1, 0, new Vector3(0, -1, 0));

      // 1, 5, 6, 2 Face direita (x+)
      Face(1, 5, 6, 2, new Vector3(1, 0, 0));

      Atualizar();
    }

    // a, b, c, d = cantos inf. esq., inf. dir., sup. dir., sup. esq. da face (vista de fora)
    private void Face(int a, int b, int c, int d, Vector3 normal)
    {
      // dois triangulos: a-b-c e a-c-d
      Vertice(vertices[a], normal, 0, 0);
      Vertice(vertices[b], normal, 1, 0);
      Vertice(vertices[c], normal, 1, 1);

      Vertice(vertices[a], normal, 0, 0);
      Vertice(vertices[c], normal, 1, 1);
      Vertice(vertices[d], normal, 0, 1);
    }

    private void Vertice(Ponto4D pto, Vector3 normal, float u, float v)
    {
      // no exemplo era base.PontosAdicionar(pto), mas ele chama ObjetoAtualizar() a cada ponto;
      // aqui adiciona tudo e atualiza uma vez so no final
      pontosLista.Add(pto);

      dados.Add((float)pto.X); dados.Add((float)pto.Y); dados.Add((float)pto.Z);
      dados.Add(normal.X); dados.Add(normal.Y); dados.Add(normal.Z);
      dados.Add(u); dados.Add(v);
    }

    private void Atualizar()
    {
      base.ObjetoAtualizar();   // VBO da biblioteca e BBox
      CriarBufferCubo();        // [AJUSTE 4]
    }

    // [AJUSTE 4]
    private void CriarBufferCubo()
    {
      float[] dadosVertices = dados.ToArray();

      _vertexBufferObject_cubo = GL.GenBuffer();
      GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBufferObject_cubo);
      GL.BufferData(BufferTarget.ArrayBuffer, dadosVertices.Length * sizeof(float), dadosVertices, BufferUsageHint.StaticDraw);

      _vertexArrayObject_cubo = GL.GenVertexArray();
      GL.BindVertexArray(_vertexArrayObject_cubo);

      // posicao
      GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 8 * sizeof(float), 0);
      GL.EnableVertexAttribArray(0);
      // normal
      GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, 8 * sizeof(float), 3 * sizeof(float));
      GL.EnableVertexAttribArray(1);
      // coordenada de textura
      GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, 8 * sizeof(float), 6 * sizeof(float));
      GL.EnableVertexAttribArray(2);
    }

    // Desenha usando a matriz global do grafo de cena (pai * filho ...)
    public void DesenharCubo(Shader shader, Camera camera)
    {
      DesenharCubo(shader, camera, ObjetoMatrizGlobal().ObterDadosOpenTK());
    }

    public void DesenharCubo(Shader shader, Camera camera, Matrix4 model)
    {
      shader.SetMatrix4("model", model);
      shader.SetMatrix4("view", camera.GetViewMatrix());
      shader.SetMatrix4("projection", camera.GetProjectionMatrix());

      shader.SetVector3("corObjeto", Cor);
      if (Textura != null)
      {
        shader.SetInt("usaTextura", 1);
        Textura.Use(TextureUnit.Texture0);
        if (TexturaEspecular != null)
          TexturaEspecular.Use(TextureUnit.Texture1);
      }
      else
      {
        shader.SetInt("usaTextura", 0);
      }

      shader.Use();
      GL.BindVertexArray(_vertexArrayObject_cubo);
      GL.DrawArrays(PrimitivaTipo, 0, PontosListaTamanho);
    }

    public void LiberarCubo()
    {
      GL.DeleteBuffer(_vertexBufferObject_cubo);
      GL.DeleteVertexArray(_vertexArrayObject_cubo);
    }

#if CG_DEBUG   // [AJUSTE 5] era CG_Debug
    public override string ToString()
    {
      string retorno;
      retorno = "__ Objeto Cubo _ Tipo: " + PrimitivaTipo + " _ Tamanho: " + PrimitivaTamanho + "\n";
      retorno += base.ImprimeToString();
      return (retorno);
    }
#endif

  }
}
