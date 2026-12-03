using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace MeuKanbanSprint.Services
{
    /// <summary>
    /// Gerador do Guia Rápido &amp; Ajuda interativo em HTML5 autossuficiente.
    /// Carrega os 5 prints reais embutidos no assembly (<c>Assets\Help\step1..5.jpg</c>) como Data URIs Base64,
    /// grava o arquivo em <c>%AppData%\MeuKanbanSprint\GuiaRapido_MeuKanbanSprint.html</c> e o abre no navegador padrão.
    /// </summary>
    public static class HelpGuideGenerator
    {
        private static readonly string HelpFilePath = Path.Combine(
            ProjectService.AppDataFolder,
            "GuiaRapido_MeuKanbanSprint.html"
        );

        /// <summary>Gera o HTML completo com imagens embutidas e salva em disco.</summary>
        public static string GenerateAndSave(string? customPath = null)
        {
            string targetPath = string.IsNullOrWhiteSpace(customPath) ? HelpFilePath : customPath;
            string? dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(targetPath, BuildHtml(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            return targetPath;
        }

        /// <summary>Regera o Guia Rápido em AppData e abre automaticamente no navegador padrão do Windows.</summary>
        public static void OpenInBrowser()
        {
            string path = GenerateAndSave();
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }

        /// <summary>
        /// Lê um recurso embutido (<c>EmbeddedResource</c>) do assembly e retorna como Data URI JPEG Base64,
        /// garantindo que o arquivo HTML funcione 100% offline sem arquivos externos.
        /// </summary>
        private static string LoadEmbeddedImageDataUri(string fileName)
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                string? resourceName = asm.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("." + fileName, StringComparison.OrdinalIgnoreCase));

                if (resourceName == null) return string.Empty;

                using var stream = asm.GetManifestResourceStream(resourceName);
                if (stream == null) return string.Empty;

                using var ms = new MemoryStream();
                stream.CopyTo(ms);
                string base64 = Convert.ToBase64String(ms.ToArray());
                return $"data:image/jpeg;base64,{base64}";
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string RenderScreenshotFigure(string fileName, string alt, string caption)
        {
            string dataUri = LoadEmbeddedImageDataUri(fileName);
            if (string.IsNullOrEmpty(dataUri)) return string.Empty;

            return $@"
            <figure class=""shot-frame"">
              <img src=""{dataUri}"" alt=""{alt}"" class=""shot-img"" onclick=""openLightbox(this.src, this.alt)"" title=""Clique para ampliar a imagem"" />
              <figcaption>{caption} <span class=""zoom-hint no-print"">(clique para ampliar)</span></figcaption>
            </figure>";
        }

        public static string BuildHtml()
        {
            string figStep1 = RenderScreenshotFigure(
                "step1.jpg",
                "Tela Configurar Novo Projeto — Modelo 1",
                "Tela Configurar Novo Projeto: escolha do Modelo 1, duração da 1ª Sprint e local de salvamento.");

            string figStep2 = RenderScreenshotFigure(
                "step2.jpg",
                "Tela Detalhes da Tarefa — Anotações, Prioridade, Tempo e Bloqueio",
                "Tela Detalhes da Tarefa: adicione anotações, edite qualquer campo durante o projeto e acompanhe o tempo.");

            string figStep3 = RenderScreenshotFigure(
                "step3.jpg",
                "Tela Gerenciar Sprint Atual",
                "Tela Gerenciar Sprint Atual: adicione (+) ou remova (−) tarefas da sprint, ajuste datas e encerre o ciclo.");

            string figStep4 = RenderScreenshotFigure(
                "step4.jpg",
                "Quadro Kanban — Modelo 1: Foco Individual Direto",
                "Quadro Modelo 1 em ação: 4 colunas claras, limite WIP: 1 em Fazendo e destaque visual para bloqueios.");

            string figStep5 = RenderScreenshotFigure(
                "step5.jpg",
                "Tela Relatório de Feitos (Sprint)",
                "Relatório de Feitos: indicadores reais, filtro por sprint, gráfico por prioridade e exportação em HTML/PDF ou CSV.");

            string template = @"<!DOCTYPE html>
<html lang=""pt-BR"">
<head>
  <meta charset=""UTF-8"">
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
  <title>Guia Rápido — Meu Kanban Sprint</title>
  <style>
    :root {
      --navy: #0F172A;
      --slate-800: #1E293B;
      --slate-600: #475569;
      --slate-500: #64748B;
      --border: #E2E8F0;
      --border-strong: #CBD5E1;
      --bg-page: #F1F5F9;
      --bg-card: #FFFFFF;
      --bg-subtle: #F8FAFC;
      --emerald: #059669;
      --emerald-dark: #0F766E;
      --emerald-soft: #ECFDF5;
      --blue: #2563EB;
      --blue-soft: #EFF6FF;
      --amber: #D97706;
      --amber-soft: #FFFBEB;
    }

    * { box-sizing: border-box; margin: 0; padding: 0; }
    html { scroll-behavior: smooth; }

    body {
      font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', Arial, sans-serif;
      background: var(--bg-page);
      color: var(--slate-800);
      line-height: 1.6;
      font-size: 14.5px;
      padding: 28px 16px 56px;
      -webkit-font-smoothing: antialiased;
    }

    .container {
      max-width: 1020px;
      margin: 0 auto;
      background: var(--bg-card);
      border: 1px solid var(--border);
      border-radius: 16px;
      box-shadow: 0 12px 36px rgba(15, 23, 42, 0.08);
      overflow: hidden;
    }

    /* Hero Header */
    .hero {
      background: linear-gradient(135deg, #0F172A 0%, #1E293B 60%, #134E4A 100%);
      color: #F8FAFC;
      padding: 36px 40px 28px;
      position: relative;
    }

    .hero-top {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 20px;
      flex-wrap: wrap;
    }

    .brand-row {
      display: flex;
      align-items: center;
      gap: 14px;
      margin-bottom: 12px;
    }

    .brand-icon {
      width: 44px;
      height: 44px;
      border-radius: 10px;
      background: #10B981;
      display: grid;
      grid-template-columns: 7px 14px;
      grid-template-rows: 9px 9px;
      gap: 3px;
      padding: 11px 10px;
      flex-shrink: 0;
      box-shadow: 0 4px 14px rgba(16, 185, 129, 0.35);
    }

    .brand-icon span { background: #FFFFFF; border-radius: 2px; display: block; }
    .brand-icon span:first-child { grid-row: 1 / span 2; }

    .hero-kicker {
      font-size: 11px;
      font-weight: 700;
      letter-spacing: 1.5px;
      text-transform: uppercase;
      color: #6EE7B7;
    }

    .hero h1 {
      font-size: 28px;
      font-weight: 800;
      color: #FFFFFF;
      letter-spacing: -0.4px;
      line-height: 1.2;
    }

    .hero-lead {
      margin-top: 8px;
      font-size: 15px;
      color: #CBD5E1;
      max-width: 680px;
    }

    .btn-print {
      background: rgba(255, 255, 255, 0.12);
      color: #FFFFFF;
      border: 1px solid rgba(255, 255, 255, 0.28);
      border-radius: 8px;
      padding: 9px 16px;
      font-size: 13px;
      font-weight: 600;
      cursor: pointer;
      white-space: nowrap;
      transition: background 0.15s ease;
    }

    .btn-print:hover { background: rgba(255, 255, 255, 0.22); }

    /* Quick Nav Pills */
    .quick-nav {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      margin-top: 22px;
      padding-top: 18px;
      border-top: 1px solid rgba(255, 255, 255, 0.14);
    }

    .quick-nav a {
      text-decoration: none;
      color: #E2E8F0;
      background: rgba(255, 255, 255, 0.08);
      border: 1px solid rgba(255, 255, 255, 0.16);
      padding: 6px 13px;
      border-radius: 99px;
      font-size: 12.5px;
      font-weight: 600;
      transition: all 0.15s ease;
    }

    .quick-nav a:hover {
      background: #10B981;
      border-color: #10B981;
      color: #06281E;
    }

    /* Sections */
    .section {
      padding: 30px 40px;
      border-bottom: 1px solid var(--border);
    }

    .section-eyebrow {
      font-size: 11px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 1.2px;
      color: var(--emerald-dark);
      margin-bottom: 4px;
      break-after: avoid;
      page-break-after: avoid;
    }

    .section h2 {
      font-size: 20px;
      font-weight: 800;
      color: var(--navy);
      margin-bottom: 14px;
      letter-spacing: -0.2px;
      break-after: avoid;
      page-break-after: avoid;
    }

    .section-intro {
      color: var(--slate-600);
      margin-bottom: 18px;
      max-width: 820px;
    }

    /* Concept Cards (Kanban + Sprint) */
    .concept-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 18px;
    }

    .concept-card {
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-top: 4px solid var(--emerald);
      border-radius: 12px;
      padding: 20px 22px;
    }

    .concept-card.sprint { border-top-color: var(--blue); }

    .concept-badge {
      display: inline-block;
      font-size: 11px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.7px;
      padding: 3px 9px;
      border-radius: 99px;
      margin-bottom: 10px;
      background: var(--emerald-soft);
      color: var(--emerald-dark);
    }

    .concept-card.sprint .concept-badge {
      background: var(--blue-soft);
      color: #1D4ED8;
    }

    .concept-card h3 {
      font-size: 17px;
      color: var(--navy);
      margin-bottom: 8px;
    }

    .concept-card p {
      color: var(--slate-600);
      font-size: 14px;
      margin-bottom: 10px;
    }

    .concept-key {
      font-size: 13px;
      color: var(--slate-800);
      background: #FFFFFF;
      border: 1px solid var(--border);
      border-radius: 8px;
      padding: 9px 12px;
    }

    /* Purpose Highlight */
    .purpose-box {
      background: linear-gradient(135deg, #F8FAFC 0%, #ECFDF5 100%);
      border: 1px solid #A7F3D0;
      border-left: 5px solid var(--emerald);
      border-radius: 12px;
      padding: 20px 24px;
    }

    .purpose-box p {
      color: var(--slate-800);
      font-size: 14.5px;
      margin-bottom: 14px;
    }

    .pillar-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 12px;
    }

    .pillar {
      background: #FFFFFF;
      border: 1px solid var(--border);
      border-radius: 9px;
      padding: 12px 14px;
    }

    .pillar strong {
      display: block;
      font-size: 13.5px;
      color: var(--navy);
      margin-bottom: 3px;
    }

    .pillar span {
      font-size: 12.5px;
      color: var(--slate-600);
    }

    /* Visual Mini Board (Modelo 1) */
    .mini-board {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 10px;
      margin: 18px 0 24px;
      padding: 14px;
      background: #F8FAFC;
      border: 1px solid var(--border);
      border-radius: 12px;
      break-inside: avoid;
    }

    .mini-col {
      background: #FFFFFF;
      border: 1px solid var(--border);
      border-radius: 9px;
      overflow: hidden;
      display: flex;
      flex-direction: column;
    }

    .mini-col-head {
      padding: 8px 10px;
      font-size: 12px;
      font-weight: 700;
      color: #FFFFFF;
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 4px;
    }

    .col-1 { background: #65A30D; }
    .col-2 { background: #EA580C; }
    .col-3 { background: #CA8A04; }
    .col-4 { background: #059669; }

    .wip-pill {
      font-size: 10px;
      background: rgba(255, 255, 255, 0.22);
      padding: 1px 6px;
      border-radius: 99px;
      font-weight: 700;
    }

    .mini-col-body {
      padding: 10px;
      display: flex;
      flex-direction: column;
      gap: 7px;
      font-size: 12px;
    }

    .mini-task {
      background: #F8FAFC;
      border: 1px solid var(--border);
      border-left: 3px solid #94A3B8;
      border-radius: 6px;
      padding: 7px 8px;
      color: var(--slate-800);
      font-weight: 600;
    }

    .mini-task.high { border-left-color: #EF4444; }
    .mini-task.med { border-left-color: #EAB308; }
    .mini-task.done { border-left-color: #10B981; background: #ECFDF5; }

    .mini-task small {
      display: block;
      font-weight: 500;
      font-size: 11px;
      color: var(--slate-500);
      margin-top: 2px;
    }

    /* Step-by-Step Timeline */
    .steps {
      display: flex;
      flex-direction: column;
      gap: 18px;
    }

    .step {
      display: grid;
      grid-template-columns: 44px 1fr;
      gap: 16px;
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-radius: 12px;
      padding: 18px 22px;
      align-items: start;
      break-inside: avoid;
      page-break-inside: avoid;
    }

    .step-num {
      width: 40px;
      height: 40px;
      border-radius: 10px;
      background: var(--navy);
      color: #FFFFFF;
      font-size: 16px;
      font-weight: 800;
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }

    .step h3 {
      font-size: 16px;
      color: var(--navy);
      margin-bottom: 6px;
    }

    .step p {
      font-size: 13.8px;
      color: var(--slate-600);
    }

    .ui-chip {
      display: inline-block;
      background: #FFFFFF;
      border: 1px solid var(--border-strong);
      color: var(--navy);
      font-size: 12px;
      font-weight: 700;
      padding: 1px 7px;
      border-radius: 5px;
      white-space: nowrap;
    }

    .step-tip {
      margin-top: 10px;
      font-size: 12.8px;
      color: var(--emerald-dark);
      background: var(--emerald-soft);
      border: 1px solid #A7F3D0;
      border-radius: 7px;
      padding: 8px 12px;
    }

    .step-tip.blue {
      color: #1E3A8A;
      background: #EFF6FF;
      border-color: #BFDBFE;
    }

    /* Embedded Real Screenshot Figures */
    .shot-frame {
      margin-top: 14px;
      background: #FFFFFF;
      border: 1px solid var(--border-strong);
      border-radius: 10px;
      padding: 8px;
      box-shadow: 0 4px 14px rgba(15, 23, 42, 0.06);
      break-inside: avoid;
    }

    .shot-img {
      width: 100%;
      height: auto;
      display: block;
      border-radius: 6px;
      border: 1px solid var(--border);
      cursor: zoom-in;
      transition: transform 0.15s ease, box-shadow 0.15s ease;
    }

    .shot-img:hover {
      box-shadow: 0 6px 20px rgba(15, 23, 42, 0.14);
    }

    .shot-frame figcaption {
      margin-top: 8px;
      padding: 0 4px;
      font-size: 12px;
      color: var(--slate-500);
      text-align: center;
    }

    .zoom-hint {
      color: var(--emerald-dark);
      font-weight: 600;
    }

    /* Lightbox Modal */
    .lightbox {
      display: none;
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.86);
      z-index: 9999;
      align-items: center;
      justify-content: center;
      flex-direction: column;
      padding: 24px;
      cursor: zoom-out;
    }

    .lightbox.open { display: flex; }

    .lightbox img {
      max-width: 94vw;
      max-height: 84vh;
      border-radius: 10px;
      box-shadow: 0 20px 60px rgba(0, 0, 0, 0.5);
      border: 2px solid rgba(255, 255, 255, 0.2);
    }

    .lightbox-cap {
      margin-top: 12px;
      color: #E2E8F0;
      font-size: 13.5px;
      text-align: center;
    }

    /* Other Models Grid */
    .models-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 14px;
      margin-bottom: 14px;
    }

    .model-card {
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-top: 4px solid var(--blue);
      border-radius: 11px;
      padding: 16px 18px;
      break-inside: avoid;
    }

    .model-card.m3 { border-top-color: var(--amber); }
    .model-card.m4 { border-top-color: var(--navy); }

    .model-tag {
      display: inline-block;
      font-size: 10.5px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.6px;
      padding: 2px 8px;
      border-radius: 99px;
      margin-bottom: 8px;
      background: var(--blue-soft);
      color: #1D4ED8;
    }

    .model-card.m3 .model-tag { background: var(--amber-soft); color: #B45309; }
    .model-card.m4 .model-tag { background: #E2E8F0; color: var(--navy); }

    .model-card h3 {
      font-size: 15px;
      color: var(--navy);
      margin-bottom: 6px;
    }

    .model-card p {
      font-size: 13px;
      color: var(--slate-600);
      margin-bottom: 8px;
    }

    .model-cols {
      font-size: 11.8px;
      color: var(--slate-500);
      font-weight: 600;
    }

    .migrate-note {
      background: #EFF6FF;
      border: 1px solid #BFDBFE;
      color: #1E3A8A;
      border-radius: 9px;
      padding: 11px 15px;
      font-size: 13.2px;
    }

    /* Tips & Shortcuts */
    .tips-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 12px;
    }

    .tip-card {
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-radius: 10px;
      padding: 14px 16px;
      break-inside: avoid;
    }

    .tip-card > strong {
      display: block;
      font-size: 13.5px;
      color: var(--navy);
      margin-bottom: 4px;
    }

    .tip-card p {
      font-size: 12.8px;
      color: var(--slate-600);
    }

    kbd {
      display: inline-block;
      background: #FFFFFF;
      border: 1px solid var(--border-strong);
      border-bottom-width: 2px;
      border-radius: 4px;
      padding: 1px 6px;
      font-family: Consolas, monospace;
      font-size: 11.5px;
      font-weight: 700;
      color: var(--navy);
    }

    /* Footer */
    .footer {
      background: var(--bg-subtle);
      padding: 18px 40px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 10px;
      font-size: 12.5px;
      color: var(--slate-500);
    }

    @media screen and (max-width: 820px) {
      .hero, .section, .footer { padding-left: 22px; padding-right: 22px; }
      .concept-grid, .pillar-grid, .models-grid, .tips-grid { grid-template-columns: 1fr; }
      .mini-board { grid-template-columns: repeat(2, 1fr); }
    }

    @media print {
      @page { size: A4 portrait; margin: 11mm; }
      * { -webkit-print-color-adjust: exact !important; print-color-adjust: exact !important; }
      body { background: #FFFFFF; padding: 0; font-size: 11px; }
      .container { box-shadow: none; border: none; border-radius: 0; max-width: none; }
      .no-print, .lightbox { display: none !important; }
      .hero { padding: 18px 20px; }
      .section { padding: 14px 20px; }
      .shot-frame { padding: 5px; box-shadow: none; }
      .shot-img { max-height: 280px; object-fit: contain; }
      #atalhos { break-inside: avoid; page-break-inside: avoid; }
      .footer { padding: 10px 20px; }
    }
  </style>
</head>
<body>
  <div class=""container"">

    <!-- HERO -->
    <header class=""hero"">
      <div class=""hero-top"">
        <div>
          <div class=""brand-row"">
            <div class=""brand-icon"" aria-hidden=""true"">
              <span></span><span></span><span></span>
            </div>
            <div>
              <div class=""hero-kicker"">Guia Rápido &amp; Ajuda</div>
              <h1>Meu Kanban Sprint</h1>
            </div>
          </div>
          <p class=""hero-lead"">
            Tudo o que você precisa para entender Kanban e Sprint em 2 minutos e colocar seu primeiro projeto em ação com clareza, foco e exemplos reais das telas.
          </p>
        </div>
        <button class=""btn-print no-print"" onclick=""window.print()"">Imprimir / Salvar PDF</button>
      </div>

      <nav class=""quick-nav no-print"" aria-label=""Navegação rápida"">
        <a href=""#conceitos"">O que é Kanban e Sprint</a>
        <a href=""#finalidade"">Finalidade do Software</a>
        <a href=""#passo-a-passo"">Passo a Passo (Modelo 1)</a>
        <a href=""#outros-modelos"">Outros Modelos</a>
        <a href=""#atalhos"">Dicas &amp; Atalhos</a>
      </nav>
    </header>

    <!-- 1. CONCEITOS -->
    <section id=""conceitos"" class=""section"">
      <div class=""section-eyebrow"">Fundamentos</div>
      <h2>O que é Kanban e o que é Sprint?</h2>
      <div class=""concept-grid"">
        <article class=""concept-card"">
          <span class=""concept-badge"">Fluxo Visual</span>
          <h3>Kanban</h3>
          <p>
            É um método visual de organizar o trabalho em <strong>colunas que representam etapas</strong> (como <em>A Fazer</em>, <em>Fazendo</em> e <em>Feito</em>). Cada tarefa é um cartão que avança da esquerda para a direita até ser concluída.
          </p>
          <div class=""concept-key"">
            <strong>Regra de ouro (WIP):</strong> limitar quantas tarefas ficam em <em>Fazendo</em> ao mesmo tempo evita sobrecarga e ajuda você a <strong>terminar o que começou</strong> antes de puxar outra coisa.
          </div>
        </article>

        <article class=""concept-card sprint"">
          <span class=""concept-badge"">Ritmo &amp; Meta</span>
          <h3>Sprint</h3>
          <p>
            É um <strong>ciclo curto com data de início e término</strong> (geralmente 1 ou 2 semanas) no qual você escolhe um conjunto realista de tarefas para entregar até o final do período.
          </p>
          <div class=""concept-key"">
            <strong>Regra de ouro:</strong> uma sprint por vez. Ao encerrar a sprint atual, você avalia o que foi entregue, devolve pendências para a reserva e inicia a próxima com a mente limpa.
          </div>
        </article>
      </div>
    </section>

    <!-- 2. FINALIDADE -->
    <section id=""finalidade"" class=""section"">
      <div class=""section-eyebrow"">Por que usar</div>
      <h2>Finalidade do Meu Kanban Sprint</h2>
      <div class=""purpose-box"">
        <p>
          O <strong>Meu Kanban Sprint</strong> combina o melhor dos dois mundos: a <strong>simplicidade visual do Kanban</strong> com a <strong>disciplina e medição de entregas das Sprints</strong> — tudo em um aplicativo desktop leve, rápido e <strong>100% local</strong> (seus projetos ficam salvos em arquivos <code>.kanban</code> no seu computador, sem depender de nuvem ou assinatura).
        </p>
        <div class=""pillar-grid"">
          <div class=""pillar"">
            <strong>Foco no que importa</strong>
            <span>Controle de limite WIP, prioridades claras e destaque visual para tarefas bloqueadas.</span>
          </div>
          <div class=""pillar"">
            <strong>Anotações vivas &amp; histórico real</strong>
            <span>Edite qualquer cartão durante o projeto, registre notas e acompanhe datas e tempos reais.</span>
          </div>
          <div class=""pillar"">
            <strong>Relatórios prontos</strong>
            <span>Painel de indicadores com exportação executiva em HTML/PDF (com todas as anotações) e CSV.</span>
          </div>
        </div>
      </div>
    </section>

    <!-- 3. PASSO A PASSO (MODELO 1) -->
    <section id=""passo-a-passo"" class=""section"">
      <div class=""section-eyebrow"">Na Prática</div>
      <h2>Passo a Passo: seu primeiro projeto no Modelo 1</h2>
      <p class=""section-intro"">
        O <strong>Modelo 1 — Foco Individual Direto</strong> é o ponto de partida ideal: tem apenas 4 colunas e limite <strong>WIP: 1</strong> em <em>Fazendo</em> para você manter foco total em uma tarefa por vez. Veja como o fluxo funciona na prática:
      </p>

      <!-- Mini Visual Board -->
      <div class=""mini-board"" aria-label=""Exemplo visual do Modelo 1"">
        <div class=""mini-col"">
          <div class=""mini-col-head col-1""><span>1. Ideias / Reserva</span><span class=""wip-pill"">Livre</span></div>
          <div class=""mini-col-body"">
            <div class=""mini-task med"">Estudar relatório anual<small>Prio: Média</small></div>
            <div class=""mini-task"">Organizar pasta fiscal<small>Prio: Baixa</small></div>
          </div>
        </div>
        <div class=""mini-col"">
          <div class=""mini-col-head col-2""><span>2. A Fazer (Sprint)</span><span class=""wip-pill"">Livre</span></div>
          <div class=""mini-col-body"">
            <div class=""mini-task high"">Revisar apresentação<small>Prio: Alta</small></div>
          </div>
        </div>
        <div class=""mini-col"">
          <div class=""mini-col-head col-3""><span>3. Fazendo</span><span class=""wip-pill"">WIP: 1</span></div>
          <div class=""mini-col-body"">
            <div class=""mini-task high"">Finalizar proposta comercial<small>Em execução agora</small></div>
          </div>
        </div>
        <div class=""mini-col"">
          <div class=""mini-col-head col-4""><span>4. Feito</span><span class=""wip-pill"">Livre</span></div>
          <div class=""mini-col-body"">
            <div class=""mini-task done"">Atualizar cronograma<small>Concluído na Sprint 01</small></div>
          </div>
        </div>
      </div>

      <!-- 5 Steps with Real Screenshots -->
      <div class=""steps"">
        <article class=""step"">
          <div class=""step-num"">1</div>
          <div>
            <h3>Iniciar o Projeto</h3>
            <p>
              Na tela inicial, clique em <span class=""ui-chip"">+ Novo Projeto</span> (ou em <span class=""ui-chip"">Usar Modelo 1</span> para ver antes uma prévia pronta). Digite o nome do projeto — por exemplo, <em>""Organização da Semana""</em> —, mantenha o <strong>Modelo 1: Foco Individual Direto</strong>, escolha a duração da primeira sprint (<span class=""ui-chip"">1 Semana</span> ou <span class=""ui-chip"">2 Semanas</span>) e clique em <span class=""ui-chip"">Criar e Abrir Quadro</span>.
            </p>
            {{FIG_STEP_1}}
          </div>
        </article>

        <article class=""step"">
          <div class=""step-num"">2</div>
          <div>
            <h3>Adicionar Tarefas, Anotações e Editar a Qualquer Momento</h3>
            <p>
              No topo do quadro, clique em <span class=""ui-chip"">+ Nova Tarefa</span>. Preencha o título, escreva detalhes ou checklist em <strong>Descrição / Notas</strong>, escolha a <strong>Prioridade</strong> e deixe inicialmente na coluna <strong>Ideias / Reserva</strong>. Repita para listar tudo o que você tem em mente.
            </p>
            <div class=""step-tip blue"">
              <strong>Anotações vivas durante todo o projeto:</strong> você pode <strong>clicar em qualquer cartão a qualquer momento</strong> — esteja ele na Reserva, em A Fazer, em Fazendo ou até em Feito — para acrescentar novas anotações, registrar decisões, atualizar o texto, mudar prioridade, ajustar datas/horários no <em>Registro de Tempo</em> ou marcar/desmarcar bloqueio. Todas as anotações salvas aparecem completas no relatório final!
            </div>
            {{FIG_STEP_2}}
          </div>
        </article>

        <article class=""step"">
          <div class=""step-num"">3</div>
          <div>
            <h3>Gerenciar e Iniciar a Sprint</h3>
            <p>
              Clique em <span class=""ui-chip"">Gerenciar Sprint</span> na barra central do topo. Confira o nome e as datas nos calendários e clique no botão <span class=""ui-chip"">+</span> ao lado das tarefas da <em>Reserva</em> que você deseja cumprir neste ciclo (ou <span class=""ui-chip"">−</span> para devolver à reserva). Ao clicar em <span class=""ui-chip"">Salvar Alterações</span> (ou iniciar o ciclo), elas ficam organizadas em <strong>A Fazer (Sprint)</strong>.
            </p>
            {{FIG_STEP_3}}
          </div>
        </article>

        <article class=""step"">
          <div class=""step-num"">4</div>
          <div>
            <h3>Mudar Tarefas de Estado (Coluna)</h3>
            <p>
              Para trabalhar em uma tarefa, <strong>arraste e solte o cartão</strong> de <em>A Fazer (Sprint)</em> para <strong>Fazendo</strong> — o sistema registra a hora de início automaticamente. Você também pode reordenar cartões dentro da mesma coluna ou abrir o cartão para atualizar suas anotações conforme avança. Assim que terminar, arraste o cartão para <strong>Feito</strong> para registrar a data de conclusão e o tempo total.
            </p>
            <div class=""step-tip"">
              <strong>Dica:</strong> o Modelo 1 permite apenas <strong>1 cartão em Fazendo</strong> por vez (WIP: 1). Se uma tarefa ficar parada aguardando resposta ou dependência externa, clique no cartão, ative <strong>Marcar como Bloqueado</strong> e anote o motivo em <em>Descrição / Notas</em>.
            </div>
            {{FIG_STEP_4}}
          </div>
        </article>

        <article class=""step"">
          <div class=""step-num"">5</div>
          <div>
            <h3>Encerrar a Sprint e Emitir o Relatório Completo</h3>
            <p>
              Quando o período acabar, clique em <span class=""ui-chip"">Relatório de Feitos</span> para visualizar indicadores reais por sprint (ou consolidado de todas as sprints) e clique em <span class=""ui-chip"">Exportar HTML</span> para gerar um documento profissional completo com todas as anotações das tarefas, pronto para abrir no navegador e salvar em PDF. Depois, volte ao quadro, abra <span class=""ui-chip"">Gerenciar Sprint</span> e clique em <span class=""ui-chip"">Encerrar Sprint Atual</span> para fechar o ciclo e iniciar a próxima sprint.
            </p>
            {{FIG_STEP_5}}
          </div>
        </article>
      </div>
    </section>

    <!-- 4. OUTROS MODELOS -->
    <section id=""outros-modelos"" class=""section"">
      <div class=""section-eyebrow"">Evolua no seu ritmo</div>
      <h2>E os outros modelos?</h2>
      <p class=""section-intro"">
        Quando seu fluxo crescer ou envolver mais pessoas, o Meu Kanban Sprint oferece outros três modelos prontos:
      </p>

      <div class=""models-grid"">
        <article class=""model-card"">
          <span class=""model-tag"">Modelo 2</span>
          <h3>Individual com Validação</h3>
          <p>Ideal para freelancers ou tarefas que dependem de revisão/aprovação de cliente ou gestor antes de finalizar.</p>
          <div class=""model-cols"">5 colunas • Inclui ""Em Revisão"" • WIP: 1</div>
        </article>

        <article class=""model-card m3"">
          <span class=""model-tag"">Modelo 3</span>
          <h3>Geral / Multitarefa</h3>
          <p>Equilibrado para pequenas equipes ou rotinas administrativas onde até 3 atividades acontecem em paralelo.</p>
          <div class=""model-cols"">5 colunas • Em Revisão (WIP: 2) • Fazendo (WIP: 3)</div>
        </article>

        <article class=""model-card m4"">
          <span class=""model-tag"">Modelo 4</span>
          <h3>Desenvolvimento / Tech</h3>
          <p>Voltado para projetos de software e TI (Scrumban), com vocabulário técnico e etapa dedicada de validação QA.</p>
          <div class=""model-cols"">Backlog • Sprint Atual • Em Andamento • Revisão/QA • Concluído</div>
        </article>
      </div>

      <div class=""migrate-note"">
        <strong>Sem medo de escolher errado:</strong> você pode <strong>trocar de modelo a qualquer momento</strong> pelo menu no topo do quadro — todas as suas tarefas, anotações e sprints são migradas automaticamente, sem perder nenhum dado.
      </div>
    </section>

    <!-- 5. DICAS E ATALHOS -->
    <section id=""atalhos"" class=""section"">
      <div class=""section-eyebrow"">Produtividade Extra</div>
      <h2>Dicas rápidas &amp; Atalhos</h2>
      <div class=""tips-grid"">
        <div class=""tip-card"">
          <strong>Ajuste de Fonte</strong>
          <p>Use os botões <strong>A- / A+</strong> no topo da tela inicial ou pressione <kbd>Ctrl</kbd> + <kbd>+</kbd>, <kbd>Ctrl</kbd> + <kbd>-</kbd> e <kbd>Ctrl</kbd> + <kbd>0</kbd> em qualquer tela.</p>
        </div>
        <div class=""tip-card"">
          <strong>6 Temas Visuais</strong>
          <p>Alterne entre <em>Claro</em>, <em>Modo Escuro</em>, <em>Matrix (Unix)</em>, <em>Tron Azul</em>, <em>Tron Laranja</em> e <em>Tron Branco</em> no menu <strong>Tema</strong>.</p>
        </div>
        <div class=""tip-card"">
          <strong>Salvamento &amp; Ajuda Rápida</strong>
          <p>Tudo é salvo automaticamente ao mover ou editar cartões, você tem o botão <span class=""ui-chip"">Salvar</span> no quadro e pode abrir este guia de qualquer tela com <kbd>F1</kbd>.</p>
        </div>
      </div>
    </section>

    <!-- FOOTER -->
    <footer class=""footer"">
      <span><strong>Meu Kanban Sprint</strong> &bull; Guia Rápido Interativo</span>
      <span>Autor: Ciolex Costa &bull; Licença Creative Commons CC0 1.0</span>
    </footer>

  </div>

  <!-- Lightbox for full-size screenshot preview -->
  <div id=""lightbox"" class=""lightbox no-print"" onclick=""closeLightbox()"">
    <img id=""lightbox-img"" src="""" alt="""" />
    <div id=""lightbox-cap"" class=""lightbox-cap""></div>
  </div>

  <script>
    function openLightbox(src, alt) {
      var lb = document.getElementById('lightbox');
      document.getElementById('lightbox-img').src = src;
      document.getElementById('lightbox-img').alt = alt;
      document.getElementById('lightbox-cap').textContent = alt + ' — clique em qualquer lugar ou pressione Esc para fechar';
      lb.classList.add('open');
    }
    function closeLightbox() {
      document.getElementById('lightbox').classList.remove('open');
    }
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') closeLightbox();
    });
  </script>
</body>
</html>";

            return template
                .Replace("{{FIG_STEP_1}}", figStep1)
                .Replace("{{FIG_STEP_2}}", figStep2)
                .Replace("{{FIG_STEP_3}}", figStep3)
                .Replace("{{FIG_STEP_4}}", figStep4)
                .Replace("{{FIG_STEP_5}}", figStep5);
        }
    }
}
