from fastapi.testclient import TestClient

from app.main import app

client = TestClient(app)


def test_health_reports_models_not_loaded() -> None:
    response = client.get("/health")
    assert response.status_code == 200
    payload = response.json()
    assert payload["status"] == "healthy"
    assert payload["modelsLoaded"] is False
    assert "not trained" in payload["note"]


def test_predict_refuses_without_authorized_data() -> None:
    response = client.post("/predict", json={"symbol": "AAPL", "horizonDays": 5})
    assert response.status_code == 503
    assert "will not invent prices" in response.json()["detail"]
