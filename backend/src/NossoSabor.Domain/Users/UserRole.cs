namespace NossoSabor.Domain.Users;

/// <summary>O que cada conta pode fazer, da que pode menos para a que pode mais.</summary>
public enum UserRole
{
    /// <summary>Conta comum, criada no cadastro público. Não muda nada no site.</summary>
    Member,

    /// <summary>Cadastra e edita restaurantes, sem excluir e sem dar nota.</summary>
    Moderator,

    /// <summary>Autor do blog: tudo o que o moderador faz, mais excluir restaurantes e publicar avaliações.</summary>
    Admin,

    /// <summary>O dono do site: tudo o que o admin faz, mais cuidar das contas. Só existe um, definido na configuração.</summary>
    SuperAdmin,
}
