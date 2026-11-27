<%@ Page Language="VB" AutoEventWireup="true" CodeBehind="Error.aspx.vb" Inherits="TESTOPENCLAUDE.ErrorPage" EnableViewState="false" %>
<%-- Página de error amable (customErrors). Sin Site.Master ni base de datos, para que funcione aunque falle todo lo demás. --%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title><%: Heading %> · BST Training</title>
    <link href="<%: TESTOPENCLAUDE.AppAssets.Url("~/Content/Images/icon-bst-64.png") %>" rel="icon" type="image/png" />
    <style>
        body { margin: 0; min-height: 100vh; display: grid; place-items: center; padding: 24px; box-sizing: border-box;
               font-family: system-ui, -apple-system, "Segoe UI", Roboto, sans-serif; color: #12304a; background: #f4f7fa; }
        main { max-width: 440px; text-align: center; }
        img { width: 160px; height: auto; }
        h1 { margin: 22px 0 8px; font-size: 1.6rem; letter-spacing: -.02em; }
        p { margin: 0 0 22px; color: #5b6f80; line-height: 1.5; }
        a { display: inline-block; padding: 13px 22px; border-radius: 999px; color: #fff; background: #2c78a8; font-weight: 700; text-decoration: none; }
        @media (prefers-color-scheme: dark) { body { color: #e4edf5; background: #0b1620; } p { color: #a5b8c8; } }
    </style>
</head>
<body>
    <main>
        <img src="<%: ResolveUrl("~/Content/Images/logo-bst-training-dark-small.png") %>" alt="BST Training" width="229" height="120" />
        <h1><%: Heading %></h1>
        <p><%: Text %></p>
        <a href="<%: ResolveUrl("~/Default.aspx") %>">Volver al inicio</a>
    </main>
</body>
</html>
