const API_BASE = process.env.API_URL ?? process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5202';

export async function GET(
  _request: Request,
  { params }: { params: Promise<{ id: string }> }
) {
  const { id } = await params;
  const res = await fetch(`${API_BASE}/jobs/${id}`);
  const text = await res.text();
  if (!res.ok) return new Response(text, { status: res.status });
  return Response.json(JSON.parse(text));
}
