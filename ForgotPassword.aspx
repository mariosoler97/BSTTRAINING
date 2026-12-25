<%@ Page Title="Recuperar contraseña" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ForgotPassword.aspx.vb" Inherits="TESTOPENCLAUDE.ForgotPassword" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="auth-shell auth-shell-narrow">
        <section class="panel auth-card">
            <span class="eyebrow">Recuperar contraseña</span>
            <h2 role="heading" aria-level="1">¿Has olvidado tu contraseña?</h2>
            <p class="auth-lead">Pide a un administrador del club que te la restablezca. Así de fácil:</p>
            <ol class="auth-steps forgot-steps">
                <li class="is-current"><span>1</span><div>Un administrador te da una contraseña temporal.</div></li>
                <li class="is-current"><span>2</span><div>Entras con tu email y esa contraseña.</div></li>
                <li class="is-current"><span>3</span><div>La app te pedirá que la cambies por una tuya.</div></li>
            </ol>
            <a class="btn btn-accent btn-lg btn-block forgot-back" href="<%: ResolveUrl("~/Login.aspx") %>">Volver a iniciar sesión</a>
        </section>
    </div>

</asp:Content>
