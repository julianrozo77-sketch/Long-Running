#!/bin/bash
# smoke-test.sh — Verify infrastructure is working
# Run this after: cd docker && docker-compose up --build

set -e

BASE_URL="${1:-http://localhost:8080}"
CREDENTIALS="user:password"
PASS=0
FAIL=0

echo "=== Smoke Test Suite ==="
echo "Target: $BASE_URL"
echo ""

# Helper function
check() {
    local name="$1"
    local expected="$2"
    local actual="$3"

    if [ "$actual" -eq "$expected" ]; then
        echo "✅ $name (HTTP $actual)"
        PASS=$((PASS + 1))
    else
        echo "❌ $name (expected $expected, got $actual)"
        FAIL=$((FAIL + 1))
    fi
}

# Wait for services with retry loop
echo "Waiting for services to be ready..."
for i in $(seq 1 30); do
    STATUS=$(curl -s -o /dev/null -w "%{http_code}" --connect-timeout 5 --max-time 10 "$BASE_URL/api/health" 2>/dev/null || echo "000")
    if [ "$STATUS" = "200" ]; then
        echo "Services ready after ${i}s"
        break
    fi
    if [ "$i" -eq 30 ]; then
        echo "❌ Services did not become ready after 30s"
        exit 1
    fi
    sleep 1
done

# Test 1: Auth required (401 without credentials)
STATUS=$(curl -s -o /dev/null -w "%{http_code}" --connect-timeout 5 --max-time 10 "$BASE_URL/" 2>/dev/null || echo "000")
check "Auth required (no credentials)" 401 "$STATUS"

# Test 2: Auth works (200 with credentials)
STATUS=$(curl -s -o /dev/null -w "%{http_code}" --connect-timeout 5 --max-time 10 -u "$CREDENTIALS" "$BASE_URL/" 2>/dev/null || echo "000")
check "SPA loads with credentials" 200 "$STATUS"

# Test 3: Health endpoint (no auth)
STATUS=$(curl -s -o /dev/null -w "%{http_code}" --connect-timeout 5 --max-time 10 "$BASE_URL/api/health" 2>/dev/null || echo "000")
check "Health endpoint (no auth)" 200 "$STATUS"

# Test 4: SignalR negotiate
STATUS=$(curl -s -o /dev/null -w "%{http_code}" --connect-timeout 5 --max-time 10 -u "$CREDENTIALS" \
    -X POST "$BASE_URL/hubs/processing/negotiate?negotiateVersion=1" \
    -H "Content-Type: application/json" 2>/dev/null || echo "000")
check "SignalR negotiate" 200 "$STATUS"

# Summary
echo ""
echo "=== Results ==="
echo "Passed: $PASS"
echo "Failed: $FAIL"
echo ""

if [ "$FAIL" -gt 0 ]; then
    echo "❌ SMOKE TEST FAILED"
    exit 1
else
    echo "✅ ALL TESTS PASSED"
    exit 0
fi
