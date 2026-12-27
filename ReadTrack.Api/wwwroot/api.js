async function request(path, method = 'GET', body) {
  let response;
  try {
    response = await fetch('/api/' + path, {
      method,
      headers: body ? { 'Content-Type': 'application/json' } : {},
      body: JSON.stringify(body),
      signal: AbortSignal.timeout(15000)
    });
  } catch {
    throw new Error('Sem resposta da API. Verifique a conexão e tente novamente.');
  }
  if (!response.ok) {
    const errors = {
      400: 'Verifique se os dados estão completos e respeitam os limites de cada campo.',
      404: 'Registro não encontrado. Atualize a página para consultar o catálogo atual.',
      409: 'Remova ou transfira os livros deste autor antes de excluí-lo.'
    };
    throw new Error(errors[response.status] || 'Não foi possível concluir a operação. Tente novamente.');
  }
  return response.status === 204 ? null : response.json();
}

// A busca e os totais incluem todas as páginas da API.
export async function list(resource) {
  const items = [];
  for (let page = 1; ; page++) {
    const batch = await request(resource + '?pageSize=100&page=' + page);
    items.push(...batch);
    if (batch.length < 100) return items;
  }
}

export function save(resource, id, data) {
  return id ? request(resource + '/' + id, 'PUT', data) : request(resource, 'POST', data);
}

export function remove(resource, id) {
  return request(resource + '/' + id, 'DELETE');
}
