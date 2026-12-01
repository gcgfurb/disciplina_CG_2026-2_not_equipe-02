/*
 As constantes dos pré-processors estão nos arquivos ".csproj"
 desse projeto e da CG_Biblioteca.
*/

using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace gcgcg
{
  public class Mundo : GameWindow
  {
    private static Objeto mundo = null;

    private char rotuloAtual = '?';
    private Dictionary<char, Objeto> grafoLista = [];

#if CG_Gizmo
    private readonly float[] _sruEixos =
    [
       0.0f,  0.0f,  0.0f, /* X- */      1.5f,  0.0f,  0.0f, /* X+ */
       0.0f,  0.0f,  0.0f, /* Y- */      0.0f,  1.5f,  0.0f, /* Y+ */
       0.0f,  0.0f,  0.0f, /* Z- */      0.0f,  0.0f,  1.5f  /* Z+ */
    ];
    private int _vertexBufferObject_sruEixos;
    private int _vertexArrayObject_sruEixos;

    // FPS
    private int frames = 0;
    private Stopwatch stopwatch = new();
#endif

    private Shader _shaderBranca;
    private Shader _shaderVermelha;
    private Shader _shaderVerde;
    private Shader _shaderAzul;

    // um shader por tecla: [0] sem luz, [1] BasicLighting ... [6] MultipleLights
    private readonly Shader[] _shadersLuz = new Shader[7];
    private readonly string[] _nomesLuz =
    [
      "0 - sem iluminacao",
      "1 - 2-BasicLighting",
      "2 - 4-LightingMaps",
      "3 - 5-LightCasters-DirectionalLights",
      "4 - 5-LightCasters-PointLights",
      "5 - 5-LightCasters-Spotlight",
      "6 - 6-MultipleLights"
    ];
    private int modoLuz = 0;

    private Texture _texturaEquipe;
    private Texture _texturaEspecular;

    private Cubo _cuboMaior;
    private Objeto _orbita;     // objeto vazio, pai do cubo menor; girando ele o cubo menor orbita
    private Cubo _cuboMenor;
    private Cubo _lampada;      // so para mostrar onde estao as luzes (fica fora do grafo de cena)

    private const double velocidadeOrbita = 45.0;   // graus por segundo

    // Camera sintetica: sempre olhando para o centro do cubo maior (origem do SRU)
    private Camera _camera;
    private float distanciaCamera = 5.0f;
    private const float sensibilidadeMouse = 0.2f;

    // Luzes
    private readonly Vector3 posicaoLuz = new(1.2f, 1.0f, 2.0f);
    private readonly Vector3 direcaoLuz = new(-0.3f, -0.5f, -1.0f);
    private readonly Vector3[] posicoesLuzesPontuais =
    [
      new( 2.5f,  2.5f,  2.0f),
      new(-2.5f,  2.5f,  2.0f),
      new(-2.5f, -2.5f, -2.0f),
      new( 2.5f, -2.5f, -2.0f)
    ];

    public Mundo(GameWindowSettings gameWindowSettings, NativeWindowSettings nativeWindowSettings)
      : base(gameWindowSettings, nativeWindowSettings)
    {
      mundo ??= new Objeto(null, ref rotuloAtual); //padrão Singleton
    }

    protected override void OnLoad()
    {
      base.OnLoad();

      Utilitario.Diretivas();
#if CG_DEBUG
      Console.WriteLine("Tamanho interno da janela de desenho: " + FramebufferSize.X + "x" + FramebufferSize.Y);
#endif

      GL.ClearColor(0.0f, 0.0f, 0.0f, 1.0f);

      // Teste de profundidade: sem ele o cubo de tras aparece por cima do da frente.
      GL.Enable(EnableCap.DepthTest);
      // Descarta as faces de tras (as faces do Cubo estao no sentido anti-horario visto de fora).
      GL.Enable(EnableCap.CullFace);
      GL.CullFace(TriangleFace.Back);
      GL.FrontFace(FrontFaceDirection.Ccw);
      // Obs.: GL.Enable(EnableCap.Texture2D) era do OpenGL antigo (pipeline fixo). No OpenGL 3.3 core
      // isso da erro de enum invalido; a textura e ligada com GL.ActiveTexture + GL.BindTexture (Texture.Use).

      #region Shaders
      _shaderBranca = new Shader("Shaders/shader.vert", "Shaders/shaderBranca.frag");
      _shaderVermelha = new Shader("Shaders/shader.vert", "Shaders/shaderVermelha.frag");
      _shaderVerde = new Shader("Shaders/shader.vert", "Shaders/shaderVerde.frag");
      _shaderAzul = new Shader("Shaders/shader.vert", "Shaders/shaderAzul.frag");

      _shadersLuz[0] = new Shader("Shaders/iluminacao.vert", "Shaders/semIluminacao.frag");
      _shadersLuz[1] = new Shader("Shaders/iluminacao.vert", "Shaders/basicLighting.frag");
      _shadersLuz[2] = new Shader("Shaders/iluminacao.vert", "Shaders/lightingMaps.frag");
      _shadersLuz[3] = new Shader("Shaders/iluminacao.vert", "Shaders/directionalLights.frag");
      _shadersLuz[4] = new Shader("Shaders/iluminacao.vert", "Shaders/pointLights.frag");
      _shadersLuz[5] = new Shader("Shaders/iluminacao.vert", "Shaders/spotlight.frag");
      _shadersLuz[6] = new Shader("Shaders/iluminacao.vert", "Shaders/multipleLights.frag");
      #endregion

#if CG_Gizmo
      #region Eixos: SRU
      _vertexBufferObject_sruEixos = GL.GenBuffer();
      GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBufferObject_sruEixos);
      GL.BufferData(BufferTarget.ArrayBuffer, _sruEixos.Length * sizeof(float), _sruEixos, BufferUsageHint.StaticDraw);
      _vertexArrayObject_sruEixos = GL.GenVertexArray();
      GL.BindVertexArray(_vertexArrayObject_sruEixos);
      GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
      GL.EnableVertexAttribArray(0);

      stopwatch.Start();
      #endregion
#endif

      #region Texturas
      // foto da equipe (diffuse map) e o specular map usado no LightingMaps e no MultipleLights
      _texturaEquipe = Texture.LoadFromFile("Textures/equipe.png");
      _texturaEspecular = Texture.LoadFromFile("Textures/especular.png");
      #endregion

      #region Objetos: grafo de cena
      // mundo
      //  └─ cubo maior (fixo na origem do SRU, foto da equipe em todas as faces)
      //      └─ orbita (sem pontos, so gira em Z)
      //          └─ cubo menor (deslocado em x, entao fica girando em volta do cubo maior)
      _cuboMaior = new Cubo(mundo, ref rotuloAtual)
      {
        Textura = _texturaEquipe,
        TexturaEspecular = _texturaEspecular
      };

      _orbita = new Objeto(_cuboMaior, ref rotuloAtual);

      _cuboMenor = new Cubo(_orbita, ref rotuloAtual)
      {
        Cor = new Vector3(1.0f, 0.5f, 0.31f)
      };
      _cuboMenor.MatrizEscalaXYZ(0.3, 0.3, 0.3);
      _cuboMenor.MatrizTranslacaoXYZ(3.0, 0.0, 0.0);

      _lampada = new Cubo(null, ref rotuloAtual);

      Grafocena.GrafocenaAtualizar(mundo, grafoLista);
      #endregion

      _camera = new Camera(Vector3.UnitZ * distanciaCamera, FramebufferSize.X / (float)FramebufferSize.Y);
      AtualizarCamera();

      Ajuda();
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
      base.OnRenderFrame(e);

      GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

      Shader shaderAtual = _shadersLuz[modoLuz];
      ConfigurarLuz(shaderAtual);

      // percorre o grafo de cena e desenha os cubos (o mundo e a orbita nao tem pontos)
      foreach (var objeto in grafoLista.Values)
      {
        if (objeto is Cubo cubo)
          cubo.DesenharCubo(shaderAtual, _camera);
      }

      DesenharLampadas();

#if CG_Gizmo
      Gizmo_Sru3D();

      frames++;
      if (stopwatch.ElapsedMilliseconds >= 1000)
      {
#if CG_DEBUG
        // Console.WriteLine($"FPS: {frames}");
#endif
        frames = 0;
        stopwatch.Restart();
      }
#endif
      SwapBuffers();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
      base.OnUpdateFrame(e);

      // cubo menor orbitando: rotacao em Z da "orbita" (angulo positivo = anti-horario)
      _orbita.MatrizRotacao(velocidadeOrbita * e.Time);

      #region Teclado
      var estadoTeclado = KeyboardState;
      if (estadoTeclado.IsKeyPressed(Keys.Escape))
        Close();
      if (estadoTeclado.IsKeyPressed(Keys.H))
        Ajuda();
      if (estadoTeclado.IsKeyPressed(Keys.G))
        mundo.GrafocenaImprimir("");
      if (estadoTeclado.IsKeyPressed(Keys.P))
        Console.WriteLine(_cuboMaior.ToString());

      if (estadoTeclado.IsKeyPressed(Keys.D0) || estadoTeclado.IsKeyPressed(Keys.KeyPad0))
        TrocarLuz(0);
      if (estadoTeclado.IsKeyPressed(Keys.D1) || estadoTeclado.IsKeyPressed(Keys.KeyPad1))
        TrocarLuz(1);
      if (estadoTeclado.IsKeyPressed(Keys.D2) || estadoTeclado.IsKeyPressed(Keys.KeyPad2))
        TrocarLuz(2);
      if (estadoTeclado.IsKeyPressed(Keys.D3) || estadoTeclado.IsKeyPressed(Keys.KeyPad3))
        TrocarLuz(3);
      if (estadoTeclado.IsKeyPressed(Keys.D4) || estadoTeclado.IsKeyPressed(Keys.KeyPad4))
        TrocarLuz(4);
      if (estadoTeclado.IsKeyPressed(Keys.D5) || estadoTeclado.IsKeyPressed(Keys.KeyPad5))
        TrocarLuz(5);
      if (estadoTeclado.IsKeyPressed(Keys.D6) || estadoTeclado.IsKeyPressed(Keys.KeyPad6))
        TrocarLuz(6);

      if (estadoTeclado.IsKeyPressed(Keys.Z))   // volta a camera para a posicao inicial
      {
        _camera.Yaw = -90.0f;
        _camera.Pitch = 0.0f;
        distanciaCamera = 5.0f;
      }
      #endregion

      #region Mouse
      // segurando o botao esquerdo e arrastando gira a camera em volta do cubo maior
      if (MouseState.IsButtonDown(MouseButton.Left))
      {
        _camera.Yaw += MouseState.Delta.X * sensibilidadeMouse;
        _camera.Pitch -= MouseState.Delta.Y * sensibilidadeMouse;   // a Camera ja limita o pitch em +-89
      }
      // rodinha aproxima/afasta
      if (MouseState.ScrollDelta.Y != 0)
        distanciaCamera = Math.Clamp(distanciaCamera - MouseState.ScrollDelta.Y * 0.5f, 3.0f, 15.0f);

      AtualizarCamera();
      #endregion
    }

    // A camera fica numa "esfera" em volta da origem: a posicao e o contrario do Front,
    // assim ela sempre olha para o centro do cubo maior.
    private void AtualizarCamera()
    {
      _camera.Position = -_camera.Front * distanciaCamera;
    }

    private void TrocarLuz(int modo)
    {
      modoLuz = modo;
      Console.WriteLine("Iluminacao: " + _nomesLuz[modoLuz]);
    }

    // Passa para o shader os valores da luz escolhida. O Shader da biblioteca ignora
    // uniform que nao existe, entao da para mandar so o que cada exemplo usa.
    private void ConfigurarLuz(Shader shader)
    {
      shader.SetVector3("viewPos", _camera.Position);
      shader.SetInt("material.diffuse", 0);    // GL.ActiveTexture(Texture0)
      shader.SetInt("material.specular", 1);   // GL.ActiveTexture(Texture1)
      shader.SetFloat("material.shininess", 32.0f);

      switch (modoLuz)
      {
        case 1: // 2-BasicLighting
          shader.SetVector3("lightPos", posicaoLuz);
          shader.SetVector3("lightColor", new Vector3(1.0f, 1.0f, 1.0f));
          break;

        case 2: // 4-LightingMaps
          shader.SetVector3("light.position", posicaoLuz);
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 3: // 5-LightCasters-DirectionalLights
          shader.SetVector3("light.direction", direcaoLuz);
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 4: // 5-LightCasters-PointLights
          shader.SetVector3("light.position", posicaoLuz);
          shader.SetFloat("light.constant", 1.0f);
          shader.SetFloat("light.linear", 0.09f);
          shader.SetFloat("light.quadratic", 0.032f);
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 5: // 5-LightCasters-Spotlight (lanterna presa na camera)
          shader.SetVector3("light.position", _camera.Position);
          shader.SetVector3("light.direction", _camera.Front);
          shader.SetFloat("light.cutOff", MathF.Cos(MathHelper.DegreesToRadians(12.5f)));
          shader.SetFloat("light.outerCutOff", MathF.Cos(MathHelper.DegreesToRadians(17.5f)));
          shader.SetFloat("light.constant", 1.0f);
          shader.SetFloat("light.linear", 0.09f);
          shader.SetFloat("light.quadratic", 0.032f);
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 6: // 6-MultipleLights: 1 direcional + 4 pontuais + 1 holofote
          shader.SetVector3("dirLight.direction", direcaoLuz);
          shader.SetVector3("dirLight.ambient", new Vector3(0.05f));
          shader.SetVector3("dirLight.diffuse", new Vector3(0.4f));
          shader.SetVector3("dirLight.specular", new Vector3(0.5f));

          for (int i = 0; i < posicoesLuzesPontuais.Length; i++)
          {
            shader.SetVector3($"pointLights[{i}].position", posicoesLuzesPontuais[i]);
            shader.SetVector3($"pointLights[{i}].ambient", new Vector3(0.05f));
            shader.SetVector3($"pointLights[{i}].diffuse", new Vector3(0.8f));
            shader.SetVector3($"pointLights[{i}].specular", new Vector3(1.0f));
            shader.SetFloat($"pointLights[{i}].constant", 1.0f);
            shader.SetFloat($"pointLights[{i}].linear", 0.09f);
            shader.SetFloat($"pointLights[{i}].quadratic", 0.032f);
          }

          shader.SetVector3("spotLight.position", _camera.Position);
          shader.SetVector3("spotLight.direction", _camera.Front);
          shader.SetVector3("spotLight.ambient", new Vector3(0.0f));
          shader.SetVector3("spotLight.diffuse", new Vector3(1.0f));
          shader.SetVector3("spotLight.specular", new Vector3(1.0f));
          shader.SetFloat("spotLight.constant", 1.0f);
          shader.SetFloat("spotLight.linear", 0.09f);
          shader.SetFloat("spotLight.quadratic", 0.032f);
          shader.SetFloat("spotLight.cutOff", MathF.Cos(MathHelper.DegreesToRadians(12.5f)));
          shader.SetFloat("spotLight.outerCutOff", MathF.Cos(MathHelper.DegreesToRadians(17.5f)));
          break;
      }
    }

    // Cubinhos brancos onde estao as luzes que tem posicao (igual nos exemplos do LearnOpenTK)
    private void DesenharLampadas()
    {
      if (modoLuz == 1 || modoLuz == 2 || modoLuz == 4)
      {
        DesenharLampada(posicaoLuz);
      }
      else if (modoLuz == 6)
      {
        foreach (var posicao in posicoesLuzesPontuais)
          DesenharLampada(posicao);
      }
    }

    private void DesenharLampada(Vector3 posicao)
    {
      Matrix4 model = Matrix4.CreateScale(0.1f) * Matrix4.CreateTranslation(posicao);
      _lampada.DesenharCubo(_shaderBranca, _camera, model);
    }

    private static void Ajuda()
    {
      Console.WriteLine(" --- Teclas: ");
      Console.WriteLine(" [0] sem iluminacao (so textura/cor)");
      Console.WriteLine(" [1] 2-BasicLighting");
      Console.WriteLine(" [2] 4-LightingMaps");
      Console.WriteLine(" [3] 5-LightCasters-DirectionalLights");
      Console.WriteLine(" [4] 5-LightCasters-PointLights");
      Console.WriteLine(" [5] 5-LightCasters-Spotlight");
      Console.WriteLine(" [6] 6-MultipleLights");
      Console.WriteLine(" [mouse esquerdo + arrastar] gira a camera em volta do cubo maior");
      Console.WriteLine(" [rodinha] aproxima/afasta   [Z] camera inicial");
      Console.WriteLine(" [G] imprime grafo de cena   [P] imprime cubo maior   [H] ajuda   [Esc] sair");
    }

    protected override void OnResize(ResizeEventArgs e)
    {
      base.OnResize(e);

#if CG_DEBUG
      Console.WriteLine("Tamanho interno da janela de desenho: " + FramebufferSize.X + "x" + FramebufferSize.Y);
#endif
      GL.Viewport(0, 0, FramebufferSize.X, FramebufferSize.Y);
      if (_camera != null)
        _camera.AspectRatio = FramebufferSize.X / (float)FramebufferSize.Y;
    }

    protected override void OnUnload()
    {
      mundo.OnUnload();
      _lampada.OnUnload();
      _cuboMaior.LiberarCubo();
      _cuboMenor.LiberarCubo();
      _lampada.LiberarCubo();

      GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
      GL.BindVertexArray(0);
      GL.UseProgram(0);

      GL.DeleteBuffer(_vertexBufferObject_sruEixos);
      GL.DeleteVertexArray(_vertexArrayObject_sruEixos);

      GL.DeleteProgram(_shaderBranca.Handle);
      GL.DeleteProgram(_shaderVermelha.Handle);
      GL.DeleteProgram(_shaderVerde.Handle);
      GL.DeleteProgram(_shaderAzul.Handle);
      foreach (var shader in _shadersLuz)
        GL.DeleteProgram(shader.Handle);

      GL.DeleteTexture(_texturaEquipe.Handle);
      GL.DeleteTexture(_texturaEspecular.Handle);

      base.OnUnload();
    }

#if CG_Gizmo
    private void Gizmo_Sru3D()
    {
#if CG_OpenGL && !CG_DirectX
      var model = Matrix4.Identity;
      GL.BindVertexArray(_vertexArrayObject_sruEixos);
      // EixoX
      _shaderVermelha.SetMatrix4("model", model);
      _shaderVermelha.SetMatrix4("view", _camera.GetViewMatrix());
      _shaderVermelha.SetMatrix4("projection", _camera.GetProjectionMatrix());
      _shaderVermelha.Use();
      GL.DrawArrays(PrimitiveType.Lines, 0, 2);
      // EixoY
      _shaderVerde.SetMatrix4("model", model);
      _shaderVerde.SetMatrix4("view", _camera.GetViewMatrix());
      _shaderVerde.SetMatrix4("projection", _camera.GetProjectionMatrix());
      _shaderVerde.Use();
      GL.DrawArrays(PrimitiveType.Lines, 2, 2);
      // EixoZ
      _shaderAzul.SetMatrix4("model", model);
      _shaderAzul.SetMatrix4("view", _camera.GetViewMatrix());
      _shaderAzul.SetMatrix4("projection", _camera.GetProjectionMatrix());
      _shaderAzul.Use();
      GL.DrawArrays(PrimitiveType.Lines, 4, 2);
#elif CG_DirectX && !CG_OpenGL
      Console.WriteLine(" .. Coloque aqui o seu código em DirectX");
#elif (CG_DirectX && CG_OpenGL) || (!CG_DirectX && !CG_OpenGL)
      Console.WriteLine(" .. ERRO de Render - escolha OpenGL ou DirectX !!");
#endif
    }
#endif

  }
}
