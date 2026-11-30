namespace Xaquiamuni.Aplicacao.Imagens;

public interface IPrepararUploadImagemProduto
{
    Task<IUploadImagemProduto> PrepararAsync(string chave, CancellationToken cancellationToken);
}

public interface IUploadImagemProduto : IAsyncDisposable
{
    Task ArmazenarAsync(Stream conteudo, CancellationToken cancellationToken);
    Task ConfirmarBloqueioAsync(CancellationToken cancellationToken);
}
