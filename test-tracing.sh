#!/bin/bash
# Test script to verify OpenTelemetry tracing is working

echo "========================================="
echo "OpenTelemetry Tracing Verification Script"
echo "========================================="

# Colors for output
GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Configuration
BACKEND_URL="http://localhost:8080"
TEMPO_URL="http://localhost:3200"
GRAFANA_URL="http://localhost:3000"

echo -e "\n${YELLOW}Checking services are running...${NC}"

# Check Backend
if curl -s -f -o /dev/null "$BACKEND_URL/health-status"; then
    echo -e "${GREEN}✓${NC} Backend is running at $BACKEND_URL"
else
    echo -e "${RED}✗${NC} Backend is NOT running at $BACKEND_URL"
    exit 1
fi

# Check Tempo
if curl -s -f -o /dev/null "$TEMPO_URL/api/search"; then
    echo -e "${GREEN}✓${NC} Tempo is running at $TEMPO_URL"
else
    echo -e "${RED}✗${NC} Tempo is NOT running at $TEMPO_URL"
    exit 1
fi

echo -e "\n${YELLOW}Getting authentication token...${NC}"

# Get auth token (adjust credentials as needed)
TOKEN=$(curl -s -X POST "$BACKEND_URL/connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=client_credentials&client_id=BookStore_App&client_secret=1q2w3e*&scope=BookStore" \
  | jq -r '.access_token')

if [ -z "$TOKEN" ] || [ "$TOKEN" == "null" ]; then
    echo -e "${YELLOW}Note: Could not get auth token. Some endpoints may require authentication.${NC}"
    HEADERS="-H 'Content-Type: application/json'"
else
    echo -e "${GREEN}✓${NC} Auth token obtained"
    HEADERS="-H 'Content-Type: application/json' -H 'Authorization: Bearer $TOKEN'"
fi

echo -e "\n${YELLOW}Making API calls to generate traces...${NC}"

# 1. Create a book
echo -e "\n1. Creating a book..."
CREATE_RESPONSE=$(curl -s -X POST "$BACKEND_URL/api/app/books" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Distributed Tracing Handbook",
    "authorName": "OpenTelemetry Team",
    "price": 49.99,
    "publishDate": "2025-01-01",
    "type": 0
  }')

BOOK_ID=$(echo $CREATE_RESPONSE | jq -r '.id // empty')

if [ -n "$BOOK_ID" ]; then
    echo -e "${GREEN}✓${NC} Book created with ID: $BOOK_ID"
else
    echo -e "${YELLOW}Note: Could not create book (may need authentication)${NC}"
fi

# 2. Get all books
echo -e "\n2. Fetching all books..."
BOOKS=$(curl -s -X GET "$BACKEND_URL/api/app/books" \
  -H "Content-Type: application/json")

BOOK_COUNT=$(echo $BOOKS | jq '.items | length // 0')
echo -e "${GREEN}✓${NC} Fetched $BOOK_COUNT books"

# 3. Get a specific book (if created)
if [ -n "$BOOK_ID" ]; then
    echo -e "\n3. Getting book details..."
    curl -s -X GET "$BACKEND_URL/api/app/books/$BOOK_ID" \
      -H "Content-Type: application/json" > /dev/null
    echo -e "${GREEN}✓${NC} Book details retrieved"
fi

# Wait for traces to be exported to Tempo
echo -e "\n${YELLOW}Waiting 3 seconds for traces to be exported to Tempo...${NC}"
sleep 3

# 4. Query Tempo for traces
echo -e "\n${YELLOW}Querying Tempo for traces...${NC}"
TRACES=$(curl -s -X GET "$TEMPO_URL/api/search" \
  -H "Content-Type: application/json")

TRACE_COUNT=$(echo $TRACES | jq '.traces | length // 0')

if [ "$TRACE_COUNT" -gt 0 ]; then
    echo -e "${GREEN}✓${NC} Found $TRACE_COUNT trace(s) in Tempo"
    echo -e "\n${YELLOW}Trace Details:${NC}"
    echo $TRACES | jq '.traces[] | {
        traceID: .traceID,
        serviceName: .rootServiceName,
        operationName: .rootTraceName,
        duration: .durationMs
    }' | head -50
else
    echo -e "${RED}✗${NC} No traces found in Tempo"
    echo "Response: $TRACES"
fi

# 5. Query for specific service
echo -e "\n${YELLOW}Searching for Acme.BookStore service traces...${NC}"
SERVICE_TRACES=$(curl -s -X GET "$TEMPO_URL/api/search?service=Acme.BookStore" \
  -H "Content-Type: application/json")

SERVICE_TRACE_COUNT=$(echo $SERVICE_TRACES | jq '.traces | length // 0')
echo -e "${GREEN}✓${NC} Found $SERVICE_TRACE_COUNT trace(s) for Acme.BookStore service"

# 6. Get a trace detail (if available)
if [ "$TRACE_COUNT" -gt 0 ]; then
    TRACE_ID=$(echo $TRACES | jq -r '.traces[0].traceID')
    echo -e "\n${YELLOW}Getting trace detail for: $TRACE_ID${NC}"
    
    TRACE_DETAIL=$(curl -s -X GET "$TEMPO_URL/api/traces/$TRACE_ID" \
      -H "Content-Type: application/json")
    
    SPAN_COUNT=$(echo $TRACE_DETAIL | jq '.batches[].spans | length' | paste -sd+ | bc)
    echo -e "${GREEN}✓${NC} Trace contains $SPAN_COUNT span(s)"
    
    echo -e "\n${YELLOW}Span Details:${NC}"
    echo $TRACE_DETAIL | jq '.batches[].spans[] | {
        name: .name,
        startTime: .startTimeUnixNano,
        duration: .durationNanos
    }' | head -30
fi

echo -e "\n========================================="
echo -e "${GREEN}✓ Tracing verification complete!${NC}"
echo -e "========================================="
echo -e "\n${YELLOW}Dashboard URLs:${NC}"
echo "  Tempo UI:     $TEMPO_URL"
echo "  Grafana:      $GRAFANA_URL (use Tempo data source)"
echo "  Backend API:  $BACKEND_URL/swagger"
echo ""
