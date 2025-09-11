check_mssql() {
  echo -n "SQL Server (${C_MSSQL}): "
  if ! check_container "$C_MSSQL"; then fail; return; fi
  check_health "$C_MSSQL" >/dev/null || true
  if docker exec "$C_MSSQL" /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "${MSSQL_SA}" -Q "SELECT 1" >/dev/null 2>&1; then
    ok
  else
    # Intento alterno: crear DB demo si falta y volver a probar
    docker exec "$C_MSSQL" /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "${MSSQL_SA}" -Q "IF DB_ID('demo') IS NULL CREATE DATABASE demo" >/dev/null 2>&1 || true
    if docker exec "$C_MSSQL" /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "${MSSQL_SA}" -Q "SELECT 1" >/dev/null 2>&1; then
      ok
    else
      fail
      echo -e "   Sugerencia: espera unos segundos (SQL Server tarda en iniciar) y reintenta."
    fi
  fi
}

check_mongo() {
  echo -n "MongoDB (${C_MONGO}): "
  if ! check_container "$C_MONGO"; then fail; return; fi
  check_health "$C_MONGO" >/dev/null || true
  # Retorna 1 si ok != 1
  if docker exec "$C_MONGO" mongosh --quiet --eval "db.getSiblingDB('${MONGO_DB}').runCommand({ping:1}).ok" 2>/dev/null | grep -q "^1$"; then
    ok
  else
    fail
    echo -e "   Sugerencia: revisa logs: docker logs ${C_MONGO}"
  fi
}

main() {
  # Verifica docker
  if ! command -v docker >/dev/null 2>&1; then
    echo -e "${RED}Docker no está instalado o no está en PATH.${NORMAL}"
    exit 1
  fi

  echo -e "== Verificación de bases con docker exec (WSL) ==\n"
  check_postgres
  check_mysql
  check_mssql
  check_mongo

  echo -e "\nListo. Si alguna marcó FAIL, revisa las sugerencias impresas arriba."
}

main "$@"