
from datetime import datetime, timezone

from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field

app = FastAPI(
    title="MarketPulse Prediction Engine",
    description="Quantitative engine for MarketPulse AI. It never invents prices or guaranteed forecasts.",
    version="0.1.0",
)


class HealthResponse(BaseModel):
    status: str
    service: str
    timestampUtc: str
    modelsLoaded: bool
    note: str


class PredictRequest(BaseModel):
    symbol: str = Field(min_length=1, max_length=16)
    horizonDays: int = Field(default=5, ge=1, le=60)


@app.get("/health", response_model=HealthResponse)
def health() -> HealthResponse:
    return HealthResponse(
        status="healthy",
        service="MarketPulse.PredictionEngine",
        timestampUtc=datetime.now(timezone.utc).isoformat(),
        modelsLoaded=False,
        note="Prediction models are not trained yet. Forecasts stay disabled until authorized historical data is stored.",
    )


@app.post("/predict")
def predict(request: PredictRequest) -> None:
    raise HTTPException(
        status_code=503,
        detail=(
            f"Prediction for {request.symbol.upper()} is unavailable. "
            "Authorized historical market data and a validated model are required. "
            "MarketPulse AI will not invent prices or guaranteed forecasts."
        ),
    )
